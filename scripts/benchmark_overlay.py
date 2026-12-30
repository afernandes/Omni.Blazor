"""Run from the repo root with Playwright installed. Compare OV06 with the working tree."""
import csv
import statistics
import subprocess
from pathlib import Path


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
        if (!m.contains(document.activeElement)) throw new Error('Initial focus missing');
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
def instrument(source):
    start = source.index("ns.contextMenuOpen =")
    prefix, body = source[:start], source[start:]
    show = "root.showPopover();" if "root.showPopover();" in body else "floating.showPopover();"
    position = ("positionFloatingPopover(entry);" if "positionFloatingPopover(entry);" in body
                else "positionFloatingPopover(entry, { openingMenu: true });")
    before = "ns.contextMenuClose(key, false);"
    after = "focusInitial();"
    assert before in body and after in body and position in body and show in source
    body = body.replace(before, "const t0 = performance.now();" + before, 1)
    body = body.replace(position, "const t1 = performance.now();" + position + "const t2 = performance.now();", 1)
    body = body.replace(after, after + "window.samples?.push([t0,t1,t2,performance.now(),window.showMs]);", 1)
    return (prefix + body).replace(show, "{const t = performance.now();" + show +
                                   "window.showMs = performance.now()-t;}", 1)


def create_page(browser, source, css):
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
        return page
    except Exception:
        page.close()
        raise


def run(browser, source, css):
    page = create_page(browser, source, css)
    try:
        elapsed, restored, samples = page.evaluate(RUN)
        assert restored
        return round(elapsed, 3), samples
    finally:
        page.close()


def check_regression(rows, limit=1.15):
    """Ignore instrumented rounds and tolerate noise in individual pairs."""
    for engine in ("webkit", "chromium", "firefox"):
        times = {}
        for name, pair, version, instrumented, elapsed, *_ in rows:
            if name != engine or int(instrumented):
                continue
            key = int(pair), version
            if key in times or not 0 < float(elapsed) < float("inf"):
                raise ValueError(f"Invalid sample for {engine} {key}")
            times[key] = float(elapsed)
        expected = {(n, v) for n in range(1, 7) for v in ("OV06", "OV12")}
        if set(times) != expected:
            raise ValueError(f"Incomplete paired measurements for {engine}")
        ratios = [times[n, "OV12"] / times[n, "OV06"] for n in range(1, 7)]
        if statistics.median(ratios) > limit:
            raise ValueError(f"{engine} median paired time exceeds {limit:.0%} of OV06")


def main():
    from playwright.sync_api import sync_playwright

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
                        phases = [round(sum(s[i+1] - s[i] for s in samples), 3) for i in range(3)]
                        phases.append(round(sum(s[4] for s in samples), 3))
                        assert len(samples) == (50 if profile else 0)
                        rows.append([engine.name, pair, label, int(profile), elapsed, *phases])
                for label, _ in versions:
                    group = [r[4:] for r in rows if r[0] == engine.name and r[2:4] == [label, int(profile)]]
                    print(engine.name, label, profile, list(map(statistics.median, zip(*group))), flush=True)
            browser.close()
    with open("docs/auditoria/overlays-ov07-ov12.csv", "w", newline="", encoding="utf8") as stream:
        csv.writer(stream, lineterminator="\n").writerows([
            ["engine", "pair", "version", "instrumented", "total_ms", "before_position_ms",
             "position_ms", "after_position_to_focus_ms", "show_included_ms"], *rows])
    check_regression(rows)


if __name__ == "__main__":
    main()
