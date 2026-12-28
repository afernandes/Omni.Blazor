"""Compare local mask or fixed-scale edit cost with a Git revision in a network-isolated Chromium page."""
import argparse
import json
import statistics
import subprocess
from pathlib import Path

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
MODULES = Path("src/Omni.Blazor/wwwroot/js/modules")
EDIT_BATCH = """
async ({version, count, fixed}) => {
    const {invoke} = await import('/' + version + '/omni-inputs.js');
    const input = document.createElement('input');
    input.dataset.omniMask = '999.999.999-99';
    document.body.append(input);
    const handle = fixed ? invoke('numericAttach', [input, false, ',', null, null, true, 2, '.', [3]])
                         : invoke('mountMask', [input]);
    try {
        const start = performance.now();
        for (let i = 0; i < count; ++i) {
            input.value = '12345678901';
            input.setSelectionRange(5, 5);
            input.dispatchEvent(new Event('input', { bubbles: true }));
            if (fixed ? input.value !== '123456789,01' || input.selectionStart !== 5
                      : input.value !== '123.456.789-01' || input.selectionStart !== 6)
                throw new Error('Unexpected value or caret');
        }
        return performance.now() - start;
    } finally {
        if (fixed) invoke('numericDetach', [input]);
        else handle.dispose();
        input.remove();
    }
}
"""


DETACH_BATCH = """
async ({version, fixed}) => {
    const {invoke} = await import('/' + version + '/omni-inputs.js');
    const refs = [];
    for (let i = 0; i < 500; i++) {
        const el = document.createElement('input');
        document.body.append(el);
        el.dataset.omniMask = '99-99';
        const mask = fixed ? invoke('numericAttach', [el, false, ',', null, null, true, 2, '.', [3]])
                           : invoke('mountMask', [el]);
        el.dispatchEvent(new InputEvent('beforeinput', {inputType: 'insertText', cancelable: true}));
        el.value = '1234';
        el.dispatchEvent(new Event('input'));
        if (fixed) invoke('numericDetach', [el]);
        else mask.dispose();
        el.remove();
        refs.push(new WeakRef(el));
    }
    return refs;
}
"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", required=True, help="Git revision containing the baseline input modules")
    parser.add_argument("--channel", default=None, help="Optional installed Chromium channel, e.g. chrome")
    parser.add_argument("--fixed", action="store_true", help="Measure fixed-scale numeric inputs")
    args = parser.parse_args()
    files = {"https://inputs.test/": ("text/html", b"<!doctype html><body></body>")}
    for path in (ROOT / MODULES).glob("*.js"):
        url = f"https://inputs.test/current/{path.name}"
        files[url] = ("text/javascript", path.read_bytes())
        if path.name in ("omni-inputs.js", "omni-module.js", "omni-mention.js", "omni-virtual-keyboard.js"):
            base = subprocess.check_output(
                ["git", "show", f"{args.base}:{(MODULES / path.name).as_posix()}"], cwd=ROOT)
            files[url.replace("/current/", "/base/")] = ("text/javascript", base)

    def serve(route):
        if route.request.url not in files:
            route.abort()
            return
        mime, body = files[route.request.url]
        route.fulfill(content_type=mime, body=body)

    with sync_playwright() as playwright:
        browser = playwright.chromium.launch(channel=args.channel)
        page = browser.new_page()
        page.route("**/*", serve)
        page.goto("https://inputs.test/")
        times = {"base": [], "current": []}
        for iteration in range(12):
            for version in (times if iteration % 2 else reversed(times)):
                duration = page.evaluate(EDIT_BATCH, {"version": version, "count": 1000, "fixed": args.fixed})
                if iteration >= 2:
                    times[version].append(duration)
        retained = {}
        cdp = page.context.new_cdp_session(page)
        for version in times:
            refs = page.evaluate_handle(DETACH_BATCH, {"version": version, "fixed": args.fixed})
            page.evaluate("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))")
            cdp.send("HeapProfiler.collectGarbage")
            retained[version] = refs.evaluate("refs => refs.filter(ref => ref.deref() !== undefined).length")
            refs.dispose()
        cdp.detach()
        print(json.dumps({"browser": browser.version, "fixed": args.fixed, "retained_of_500": retained, "base": args.base, "edits_per_batch": 1000,
                          "median_ms": {key: statistics.median(values) for key, values in times.items()},
                          "samples_ms": times}, indent=2))
        browser.close()


if __name__ == "__main__":
    main()
