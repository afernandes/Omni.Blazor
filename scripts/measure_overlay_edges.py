"""Compare OV30 and current overlays. Run from the repository root with Playwright Chromium."""
import csv
import json
import statistics
import subprocess
from pathlib import Path

from playwright.sync_api import sync_playwright

from benchmark_overlay import MODULE, ROOT, create_page
from measure_nested_overlays import measure
from overlay_retention import checkpoint, summarize

OUT = Path("docs/auditoria")
BASE = "1821fa56"
CYCLES = """
async ([mode, count, refs]) => {
    const {invoke} = await import('/overlay.js');
    const host = document.body.appendChild(document.createElement('div'));
    host.style.zoom = '1.25';
    const anchor = host.appendChild(document.createElement('button'));
    anchor.disabled = true;
    anchor.style.cssText = 'position:fixed;right:12px;bottom:14px';
    const receiver = {invokeMethodAsync: async () => {}};
    const x = innerWidth - 18, y = innerHeight - 18;
    let clipped = 0;
    const start = performance.now();
    for (let i = 0; i < count; i++) {
        const el = host.appendChild(document.createElement('div'));
        if (refs) refs.push(new WeakRef(el));
        if (mode === 'submenu') {
            el.id = 'menu-' + i;
            el.className = 'omni-context-menu';
            el.dataset.omniMenuRevision = String(i);
            el.innerHTML = '<button role="menuitem" aria-haspopup="menu">More</button>';
            invoke('contextMenuOpen', [el.id, el, x, y, false, false, receiver]);
            el.innerHTML = '<button role="menuitem">Share</button>';
            el.dataset.omniMenuLevel = '1';
            el.dataset.omniMenuFocus = '0';
            await Promise.resolve();
            if (i % 2 === 0) invoke('contextMenuClose', [el.id, false]);
        } else if (mode === 'popover') {
            el.style.cssText = 'position:fixed;bottom:50px;right:20px;width:60px;height:30px';
            el.innerHTML = '<div class="omni-popover omni-popover-bottom">Details</div>';
            invoke('popoverRegister', [el]);
            invoke('popoverAutoFlip', [el]);
            el.firstElementChild.getBoundingClientRect();
            if (!refs || i % 2 === 0) invoke('popoverUnregister', [el]);
        } else {
            el.className = 'omni-tooltip';
            el.setAttribute('popover', 'manual');
            el.style.cssText = '--omni-tip-x:' + x + 'px;--omni-tip-y:' + (y+10) + 'px';
            el.textContent = 'Delivery details '.repeat(4);
            invoke('showTooltip', refs ? [el, x, y, anchor, receiver, i] : [el, x, y]);
            const r = el.getBoundingClientRect();
            if (r.right > innerWidth || r.bottom > innerHeight || r.left < 0 || r.top < 0) clipped++;
            if (refs) anchor.dataset.omniTooltipKey = String(i);
        }
        el.remove();
        await Promise.resolve();
    }
    host.remove();
    return [performance.now() - start, clipped];
}
"""


def assets(baseline, base=BASE):
    return tuple(subprocess.check_output(["git", "show", f"{base}:{path.as_posix()}"]).decode()
                 if baseline else path.read_text(encoding="utf8")
                 for path in (ROOT / MODULE, ROOT / "css/omni.css"))


def retain(browser, files, mode, cycles=1000):
    page = create_page(browser, *files)
    session = page.context.new_cdp_session(page)
    refs = page.evaluate_handle("[]")
    try:
        page.evaluate(CYCLES, [mode, 20, None])
        samples = [checkpoint(page, session, refs, 0)]
        for cycle in (cycles // 2, cycles):
            page.evaluate(CYCLES, [mode, cycles // 2, refs])
            samples.append(checkpoint(page, session, refs, cycle))
        return summarize(samples, cycles)
    finally:
        refs.dispose()
        session.detach()
        page.close()


def compare(versions, current, cycles, scroll=None):
    rows = []
    results = {}
    with sync_playwright() as pw:
        browser = pw.chromium.launch()
        modes = ("tooltip", "popover", "scroll") if scroll else ("tooltip", "popover")
        for mode in modes:
            script = scroll if mode == "scroll" else CYCLES
            pages = {label: create_page(browser, *files) for label, files in versions.items()}
            for page in pages.values():
                page.evaluate(script, 200 if mode == "scroll" else [mode, 20, None])
            for pair in range(1, 11):
                for label in list(pages)[::1 if pair % 2 else -1]:
                    page = pages[label]
                    page.bring_to_front()
                    ms, count = page.evaluate(script, 1000 if mode == "scroll" else [mode, 50, None])
                    rows.append([mode, pair, label, round(ms, 3), count])
            for label, page in pages.items():
                page.close()
                times = [r[3] for r in rows if r[0] == mode and r[2] == label]
                print(mode, label, statistics.median(times))
        for label, files in versions.items():
            results[label] = {mode: retain(browser, files, mode, cycles)
                              for mode in ("tooltip", "popover", "submenu")}
            results[label]["nested_menu"] = measure(browser, *files)
        browser.close()
    stem = f"overlays-{current.lower()}"
    header = ["mode", "pair", "version", "ms_per_50", "clipped_tooltips"]
    if scroll:
        header[3:] = ["ms_per_batch", "clipped_tooltips_or_scroll_writes"]
    with (OUT / f"{stem}-timings.csv").open("w", newline="", encoding="utf8") as stream:
        csv.writer(stream, lineterminator="\n").writerows(
            [header, *rows])
    (OUT / f"{stem}-retention.json").write_bytes((json.dumps(results, indent=2) + "\n").encode())
    if any(row[2] == current and row[4] for row in rows):
        raise SystemExit("Unexpected tooltip clipping or redundant scroll placements")
    for mode, data in results[current].items():
        if data["growing"] or any(sample["alive"] for sample in data["samples"]):
            raise SystemExit(f"Retained elements or growing listeners in {mode}")


if __name__ == "__main__":
    compare({"OV30": assets(True), "OV36": assets(False)}, "OV36", 1000)
