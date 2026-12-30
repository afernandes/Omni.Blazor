"""Compare nested panel retention in Chromium. Run from the repository root."""
import json
import subprocess
from pathlib import Path

from playwright.sync_api import sync_playwright

from benchmark_overlay import BASE, MODULE, ROOT, create_page
from overlay_retention import checkpoint, summarize

BATCH = """
async ([refs, count]) => {
    const {invoke} = await import('/overlay.js');
    const anchor = document.querySelector('button');
    anchor.removeAttribute('aria-controls');
    const template = document.querySelector('.omni-context-menu');
    for (let i = 0; i < count; i++) {
        const panel = document.createElement('section');
        panel.setAttribute('popover', 'manual');
        const button = panel.appendChild(document.createElement('button'));
        button.setAttribute('aria-controls', 'nested');
        document.body.appendChild(panel);
        invoke('floatingPopoverOpen', [anchor, panel, 4, 'button']);
        const menu = template.cloneNode(true);
        menu.id = 'nested';
        document.body.appendChild(menu);
        invoke('contextMenuOpen', [menu.id, menu, 0, 0, true, false, null]);
        if (!menu.contains(document.activeElement)) throw new Error('Menu missed focus');
        if (refs) refs.push(new WeakRef(i % 4 < 2 ? panel : menu));
        if (i % 2 === 0) {
            invoke('contextMenuClose', [menu.id, true]);
            if (document.activeElement !== button) throw new Error('Opener missed focus');
            invoke('floatingPopoverClose', [panel]);
        }
        menu.remove();
        panel.remove();
        await Promise.resolve();
        if (i % 25 === 24) await new Promise(requestAnimationFrame);
    }
}
"""


def measure(browser, source, css):
    page = create_page(browser, source, css)
    session = page.context.new_cdp_session(page)
    refs = page.evaluate_handle("[]")
    try:
        page.evaluate(BATCH, [None, 50])
        samples = [checkpoint(page, session, refs, 0)]
        for cycle in (500, 1000):
            page.evaluate(BATCH, [refs, 500])
            samples.append(checkpoint(page, session, refs, cycle))
        return summarize(samples, 1000)
    finally:
        refs.dispose()
        session.detach()
        page.close()


def main():
    css = (ROOT / "css/omni.css").read_text(encoding="utf8")
    baseline = subprocess.check_output(["git", "show", f"{BASE}:{(ROOT / MODULE).as_posix()}"]).decode()
    with sync_playwright() as pw:
        browser = pw.chromium.launch()
        results = {name: measure(browser, source, css) for name, source in
                   (("OV06", baseline), ("OV12", (ROOT / MODULE).read_text(encoding="utf8")))}
        browser.close()
    Path("docs/auditoria/overlays-ov11.json").write_text(json.dumps(results, indent=2) + "\n", encoding="utf8")
    current = results["OV12"]
    if current["growing"] or any(row["alive"] for row in current["samples"]):
        raise SystemExit("Retained overlays or growing listener counts")


if __name__ == "__main__":
    main()
