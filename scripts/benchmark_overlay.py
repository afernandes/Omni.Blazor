"""Run from the repo root with Playwright installed. Compare OV06 with the working tree."""
import csv
import statistics
import subprocess
from pathlib import Path

from playwright.sync_api import sync_playwright

ROOT = Path("src/Omni.Blazor/wwwroot")
MODULE = "js/modules/omni-overlay.js"
BASE = "d508e4af"
RUN = """
async () => {
    const {invoke} = await import('/overlay.js');
    const template = document.querySelector('.omni-context-menu');
    template.remove();
    const btn = document.querySelector('button');
    function cycle() {
        const m = template.cloneNode(true);
        document.body.appendChild(m);
        btn.focus();
        invoke('contextMenuOpen', [m.id, m, 0, 0, true, false, null]);
        m.getBoundingClientRect();
        m.remove();
        invoke('contextMenuClose', [m.id, true]);
    }
    for (let i = 0; i < 10; i++) cycle();
    await new Promise(requestAnimationFrame);
    window.samples = [];
    const start = performance.now();
    for (let i = 0; i < 50; i++) cycle();
    return [performance.now() - start, document.activeElement === btn, window.samples];
}
"""
HTML = """<!doctype html><button aria-controls="benchmark"
style="position:fixed;left:100px;top:100px">Actions</button>
<div id="benchmark" class="omni-context-menu" style="animation:none;transition:none;visibility:hidden">
<button role="menuitem">One</button><button role="menuitem">Two</button></div>"""

# Diagnostic rounds only. Do not charge instrumentation to the paired timings.
MARKERS = [
    "ns.contextMenuClose(key, false);",
    "root.showPopover();",
    "const entry = {\n      key, root, opener, owner, promoted, original,",
    "positionFloatingPopover(entry);",
    "const focusInitial = function ()",
    "focusInitial();",
]


def instrument(source):
    start = source.index("ns.contextMenuOpen =")
    for i, marker in enumerate(MARKERS):
        pos = source.index(marker, start)
        if i == len(MARKERS) - 1:
            pos += len(marker)
        code = "const stamps = [performance.now()];" if not i else "stamps.push(performance.now());"
        if i == len(MARKERS) - 1:
            code += "window.samples?.push(stamps);"
        source = source[:pos] + code + source[pos:]
        start = pos + len(code) + len(marker)
    return source


def run(browser, source, css):
    page = browser.new_page(viewport={"width": 800, "height": 600}, reduced_motion="reduce")
    try:
        page.route("**/*", lambda r: r.fulfill(body=source, content_type="application/javascript")
                   if r.request.url.endswith("/overlay.js") else r.fulfill(body=HTML, content_type="text/html"))
        page.route("**/omni-module.js", lambda r: r.fulfill(path=ROOT / "js/modules/omni-module.js",
                                                           content_type="application/javascript"))
        page.route("**/omni-option-scroll.js", lambda r: r.fulfill(path=ROOT / "js/modules/omni-option-scroll.js",
                                                                  content_type="application/javascript"))
        page.goto("http://overlay.test/")
        page.add_style_tag(content=css)
        elapsed, restored, samples = page.evaluate(RUN)
        assert restored
        return round(elapsed, 3), samples
    finally:
        page.close()


def main():
    baseline = subprocess.check_output(["git", "show", f"{BASE}:{(ROOT / MODULE).as_posix()}"]).decode()
    current = (ROOT / MODULE).read_text(encoding="utf8")
    css = (ROOT / "css/omni.css").read_text(encoding="utf8")
    rows = []
    with sync_playwright() as pw:
        for engine in (pw.webkit, pw.chromium, pw.firefox):
            browser = engine.launch()
            versions = [("OV06", baseline), ("OV12", current)]
            for profile in (True, False):
                for pair in range(1, 7):
                    for label, source in versions[::1 if pair % 2 else -1]:
                        elapsed, samples = run(browser, instrument(source) if profile else source, css)
                        phases = [round(sum(s[i+1] - s[i] for s in samples), 3) for i in range(5)]
                        assert len(samples) == (50 if profile else 0)
                        rows.append([engine.name, pair, label, int(profile), elapsed, *phases])
                for label, _ in versions:
                    group = [r[4:] for r in rows if r[0] == engine.name and r[2:4] == [label, int(profile)]]
                    print(engine.name, label, profile, list(map(statistics.median, zip(*group))), flush=True)
            browser.close()
    with open("docs/auditoria/overlays-ov07-ov12.csv", "w", newline="", encoding="utf8") as stream:
        csv.writer(stream, lineterminator="\n").writerows([
            ["engine", "pair", "version", "instrumented", "total_ms", "setup_ms", "show_ms",
             "handlers_ms", "position_ms", "observe_focus_ms"], *rows])


if __name__ == "__main__":
    main()
