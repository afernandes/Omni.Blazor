"""Check opaque text against the dominant surface actually painted under its glyphs."""
import argparse
import io
import json
from collections import Counter
from functools import partial
from http.server import ThreadingHTTPServer
from pathlib import Path
from threading import Thread

from PIL import Image
from playwright.sync_api import sync_playwright

from contrast_samples import luminance
from serve_github_pages import GitHubPagesRequestHandler

TARGETS = {
    "chart": ".omni-chart-tick",
    "diagram": ".omni-diagram-edgelabel",
    "gantt": ".omni-gantt-bar-label",
    "mention-input": ".omni-mention-input textarea:placeholder-shown",
    "pivot": ".omni-chart-tick",
    "scheduler": ".omni-scheduler-nav-title",
    "speech-to-text": ".stt-status-detail",
    "workflow-designer": ".omni-diagram-edgelabel",
}


def measure_colors(foreground, painted, hidden):
    if foreground[3] != 255 or painted.size != hidden.size:
        raise ValueError("Only stable samples with opaque text are supported")

    def pixels(image):
        rgb = image.convert("RGB")
        return rgb.get_flattened_data() if hasattr(rgb, "get_flattened_data") else rgb.getdata()

    backgrounds = Counter(b for a, b in zip(pixels(painted), pixels(hidden)) if a != b)
    if not backgrounds:
        raise ValueError("No glyphs detected")
    background = backgrounds.most_common(1)[0][0]
    low, high = sorted([luminance(foreground[:3]), luminance(background)])
    ratio = (high + .05) / (low + .05)
    return dict(foreground=foreground[:3], background=background, ratio=round(ratio, 3), passed=ratio >= 4.5)


def prepare_probe(page):
    page.add_style_tag(content="""
        * { transition: none !important; }
        [data-contrast-probe], [data-contrast-probe]::placeholder {
            -webkit-text-fill-color: transparent !important;
            text-shadow: none !important;
        }
        text[data-contrast-probe] { fill: transparent !important; }
    """)


def inspect(el):
    el.evaluate("""el => el.scrollIntoView({block: "center", inline: "center", behavior: "instant"})""")
    el.evaluate("el => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(() => r(true))))")
    foreground = el.evaluate("""el => {
        const style = getComputedStyle(el, el.matches(':placeholder-shown') ? '::placeholder' : null);
        const ctx = document.createElement('canvas').getContext('2d');
        ctx.fillStyle = el.localName === 'text' ? style.fill : style.color;
        ctx.globalAlpha = Number(style.opacity) * (el.localName === 'text' ? Number(style.fillOpacity) : 1);
        ctx.fillRect(0, 0, 1, 1);
        return [...ctx.getImageData(0, 0, 1, 1).data];
    }""")
    painted = Image.open(io.BytesIO(el.screenshot(animations="disabled")))
    el.evaluate("el => el.setAttribute('data-contrast-probe','')")
    try:
        el.evaluate("el => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(() => r(true))))")
        hidden = Image.open(io.BytesIO(el.screenshot(animations="disabled")))
    finally:
        el.evaluate("el => el.removeAttribute('data-contrast-probe')")
    return measure_colors(foreground, painted, hidden)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    handler = partial(GitHubPagesRequestHandler, directory=str(args.site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    results = {}
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server, sync_playwright() as pw:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            browser = pw.chromium.launch()
            page = browser.new_page(locale="pt-BR", reduced_motion="reduce", viewport={"width": 1366, "height": 900})
            for route, selector in TARGETS.items():
                page.goto(f"http://127.0.0.1:{server.server_port}/Omni.Blazor/showcase/{route}")
                targets = page.locator(selector + ":visible")
                targets.first.wait_for()
                page.evaluate("document.fonts.ready.then(() => true)")
                prepare_probe(page)
                results[route] = {}
                for theme in ("light", "dark"):
                    page.evaluate("theme => document.documentElement.dataset.theme = theme", theme)
                    page.evaluate("new Promise(r => requestAnimationFrame(() => requestAnimationFrame(() => r(true))))")
                    visible = targets.all()
                    # Pivot renders independent local and remote charts on the same page.
                    samples = [inspect(el) for el in (visible if route == "pivot" else visible[:12])]
                    if not samples:
                        raise ValueError(f"No visible target for {route} {theme}")
                    results[route][theme] = samples
                args.output.write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")
            browser.close()
        finally:
            server.shutdown()
            thread.join()
    return int(any(not s["passed"] for themes in results.values() for samples in themes.values() for s in samples))


if __name__ == "__main__":
    raise SystemExit(main())
