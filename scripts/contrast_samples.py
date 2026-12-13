"""Sample painted text against the same pixels with glyphs hidden. Diagnostic only."""
import argparse
import io
import json
from functools import partial
from http.server import ThreadingHTTPServer
from pathlib import Path
from threading import Thread

from PIL import Image
from playwright.sync_api import sync_playwright
from serve_github_pages import GitHubPagesRequestHandler


def luminance(pixel):
    def linear(byte):
        c = byte / 255
        return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
    return sum(w * linear(c) for w, c in zip((.2126, .7152, .0722), pixel))


def sample(painted, background):
    if painted.size != background.size:
        return None
    ratios = []

    def pixels(image):
        rgb = image.convert("RGB")
        return rgb.get_flattened_data() if hasattr(rgb, "get_flattened_data") else rgb.getdata()

    for a, b in zip(pixels(painted), pixels(background)):
        if a != b:
            dark, light = sorted((luminance(a), luminance(b)))
            ratios.append((light + .05) / (dark + .05))
    return round(sorted(ratios)[int(.95 * len(ratios))], 2) if ratios else None


def measure(page, theme):
    page.evaluate("theme => document.documentElement.dataset.theme = theme", theme)
    page.evaluate("new Promise(r => requestAnimationFrame(() => requestAnimationFrame(() => r(true))))")
    results = []
    for el in page.evaluate_handle("window.reviewTargets").get_properties().values():
        el = el.as_element()
        if not el or not el.is_visible():
            results.append(None)
            continue
        el.scroll_into_view_if_needed()
        before = Image.open(io.BytesIO(el.screenshot(animations="disabled")))
        el.evaluate("e => e.setAttribute('data-hide-glyphs','')")
        try:
            after = Image.open(io.BytesIO(el.screenshot(animations="disabled")))
        finally:
            el.evaluate("e => e.removeAttribute('data-hide-glyphs')")
        results.append(sample(before, after))
    return results


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("axe", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    routes = json.loads(Path("docs/auditoria/evidencias/evolucao/revisao-47.json").read_bytes())
    handler = partial(GitHubPagesRequestHandler, directory=str(args.site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server, sync_playwright() as pw:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            browser = pw.chromium.launch()
            page = browser.new_page(locale="pt-BR", reduced_motion="reduce", viewport={"width": 1366, "height": 900})
            report = {}
            for route, row in routes.items():
                if "color-contrast" not in row["after"]:
                    continue
                page.goto(f"http://127.0.0.1:{server.server_port}/Omni.Blazor{route}")
                page.locator("h1").first.wait_for()
                page.evaluate("document.fonts.ready.then(() => true)")
                page.add_script_tag(path=str(args.axe))
                page.add_style_tag(content="""
                    * { transition: none !important; }
                    [data-hide-glyphs] { -webkit-text-fill-color: transparent !important; text-shadow: none !important; }
                    text[data-hide-glyphs] { fill: transparent !important; }
                """)
                target_info = page.evaluate("""async () => {
                    document.documentElement.dataset.theme = 'light';
                    const scan = await axe.run(document, {elementRef:true, runOnly:['color-contrast']});
                    window.reviewTargets = scan.incomplete.flatMap(rule => rule.nodes.map(n => n.element));
                    const axeNodes = window.reviewTargets.length;
                    if (!axeNodes && location.pathname.endsWith('/scheduler')) {
                        window.reviewTargets = [...document.querySelectorAll(
                            '.omni-scheduler-mv-cell.omni-out .omni-scheduler-mv-daynum')].slice(0, 2);
                    }
                    return {axeNodes, tags: window.reviewTargets.map(e => e.localName)};
                }""")
                report[route] = dict(**target_info, light=measure(page, "light"), dark=measure(page, "dark"),
                                     manual="pending")
                args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
            browser.close()
        finally:
            server.shutdown()
            thread.join()


if __name__ == "__main__":
    main()
