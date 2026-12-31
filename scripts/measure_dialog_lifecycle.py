"""Measure modal lifecycle, focus return and reachability on a controlled DOM."""
import argparse
import csv
import json
import statistics
import subprocess
from pathlib import Path

from playwright.sync_api import sync_playwright

from benchmark_overlay import MODULE, ROOT, create_page
from overlay_retention import checkpoint, summarize

CYCLES = """
async ([refs, count]) => {
    const {invoke} = await import('/overlay.js');
    const opener = document.querySelector('button');
    opener.focus();
    const start = performance.now();
    for (let n = 0; n < count; n++) {
        const wrap = document.createElement('div');
        wrap.className = 'omni-dialog-wrap';
        wrap.innerHTML = '<div class="omni-dialog" role="dialog" tabindex="-1" style="animation:none">' +
            '<div class="omni-dialog-head"><button data-dialog-move>Move</button>' +
            '<button data-dialog-maximize>Max</button></div><div class="omni-dialog-body"><input></div>' +
            '<button data-dialog-resize>Resize</button></div>';
        document.body.appendChild(wrap);
        const modal = wrap.firstElementChild;
        if (refs) refs.push(new WeakRef(modal));
        invoke('setupOverlay', ['sample', modal, false]);
        if (document.activeElement !== modal.querySelector('input')) throw new Error('Initial focus');
        window.dispatchEvent(new Event('resize'));
        invoke('teardownOverlay', ['sample']);
        wrap.remove();
        if (document.activeElement !== opener) throw new Error('Focus return');
    }
    return performance.now() - start;
}
"""


REVISIONS = {"OV12": "0707379b", "OV18": "4505ca4d"}


def open_page(browser, baseline):
    def asset(path):
        if baseline:
            return subprocess.check_output(["git", "show", f"{REVISIONS[baseline]}:{path.as_posix()}"]).decode()
        return path.read_text(encoding="utf8")

    return create_page(browser, asset(ROOT / MODULE), asset(ROOT / "css/omni.css"))


def measure(browser, baseline):
    page = open_page(browser, baseline)
    session = page.context.new_cdp_session(page)
    refs = page.evaluate_handle("[]")
    try:
        page.evaluate(CYCLES, [None, 50])
        samples = [checkpoint(page, session, refs, 0)]
        timings = []
        for n in range(1, 11):
            timings.append(round(page.evaluate(CYCLES, [refs, 100]), 2))
            if n in (5, 10):
                samples.append(checkpoint(page, session, refs, n * 100))
        return dict(summarize(samples, 1000), ms_per_100=timings)
    finally:
        refs.dispose()
        session.detach()
        page.close()


def measure_timings(browser, before, after):
    rows = []
    pages = {before: open_page(browser, before), after: open_page(browser, None)}
    default = CYCLES
    for button in ('move>Move', 'maximize>Max', 'resize>Resize'):
        default = default.replace(f'<button data-dialog-{button}</button>', '')
    assert "data-dialog-" not in default
    try:
        for mode, code in (("default", default), ("tools", CYCLES)):
            for page in pages.values():
                page.evaluate(code, [None, 50])
            for pair in range(1, 11):
                for label in list(pages)[::1 if pair % 2 else -1]:
                    page = pages[label]
                    page.bring_to_front()
                    elapsed = page.evaluate(code, [None, 100])
                    rows.append([mode, pair, label, round(elapsed, 2)])
            for label in pages:
                times = [r[-1] for r in rows if r[0] == mode and r[2] == label]
                print(mode, label, statistics.median(times), flush=True)
    finally:
        for page in pages.values():
            page.close()
    with Path(f"docs/auditoria/dialogs-{after.lower()}-timings.csv").open("w", newline="", encoding="utf8") as stream:
        csv.writer(stream, lineterminator="\n").writerows([["mode", "pair", "version", "ms_per_100"], *rows])


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--baseline", choices=REVISIONS, default="OV18")
    before = parser.parse_args().baseline
    after = "OV24"
    with sync_playwright() as pw:
        browser = pw.chromium.launch()
        measure_timings(browser, before, after)
        results = {before: measure(browser, before), after: measure(browser, None)}
        browser.close()
    path = Path(f"docs/auditoria/dialogs-{after.lower()}-retention.json")
    path.write_bytes((json.dumps(results, indent=2) + "\n").encode())
    current = results[after]
    if current["growing"] or any(row["alive"] for row in current["samples"]):
        raise SystemExit("Retained modal elements or growing listener counts")


if __name__ == "__main__":
    main()
