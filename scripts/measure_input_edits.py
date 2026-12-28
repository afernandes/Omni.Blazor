"""Compare local mask edit cost with a Git revision in a network-isolated Chromium page."""
import argparse
import json
import statistics
import subprocess
from pathlib import Path

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
MODULES = Path("src/Omni.Blazor/wwwroot/js/modules")
EDIT_BATCH = """
async ({version, count}) => {
    const {invoke} = await import('/' + version + '/omni-inputs.js');
    const input = document.createElement('input');
    input.dataset.omniMask = '999.999.999-99';
    document.body.append(input);
    const handle = invoke('mountMask', [input]);
    try {
        const start = performance.now();
        for (let i = 0; i < count; ++i) {
            input.value = '12345678901';
            input.setSelectionRange(5, 5);
            input.dispatchEvent(new Event('input', { bubbles: true }));
            if (input.value !== '123.456.789-01' || input.selectionStart !== 6)
                throw new Error('Unexpected value or caret');
        }
        return performance.now() - start;
    } finally {
        handle.dispose();
        input.remove();
    }
}
"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", required=True, help="Git revision containing the baseline input modules")
    parser.add_argument("--channel", default=None, help="Optional installed Chromium channel, e.g. chrome")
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
                duration = page.evaluate(EDIT_BATCH, {"version": version, "count": 1000})
                if iteration >= 2:
                    times[version].append(duration)
        print(json.dumps({"browser": browser.version, "base": args.base, "edits_per_batch": 1000,
                          "median_ms": {key: statistics.median(values) for key, values in times.items()},
                          "samples_ms": times}, indent=2))
        browser.close()


if __name__ == "__main__":
    main()
