"""Collect browser evidence for inconclusive routes. Human checks stay open."""
import argparse
import json
from functools import partial
from http.server import ThreadingHTTPServer
from pathlib import Path
from threading import Thread

from serve_github_pages import GitHubPagesRequestHandler


def inspect(page, url):
    response = page.goto(url, wait_until="domcontentloaded")
    if not response or response.status != 200:
        raise RuntimeError(url)
    page.locator("h1").first.wait_for(state="attached")
    page.evaluate("document.fonts.ready.then(() => true)")
    evidence = {"manual": "pending", "layouts": {}}
    for width, direction in ((640, "ltr"), (320, "ltr"), (320, "rtl")):
        page.set_viewport_size({"width": width, "height": 900})
        page.evaluate("dir => document.documentElement.dir = dir", direction)
        page.evaluate("new Promise(r => requestAnimationFrame(() => requestAnimationFrame(() => r(true))))")
        evidence["layouts"][f"{direction}-{width}"] = page.evaluate("""() => {
            const root = document.documentElement;
            return {overflow: root.scrollWidth - root.clientWidth,
                multipleLabels: Array.from(document.querySelectorAll('input,select,textarea'))
                    .filter(x => x.labels?.length > 1).length,
                genericNames: document.querySelectorAll(
                    'span[aria-label]:not([role]),div[aria-label]:not([role])').length};
        }""")
    page.keyboard.press("Tab")
    evidence["tabTarget"] = page.evaluate("document.activeElement.localName")
    return evidence


def regressions(results):
    if not results:
        raise ValueError("Empty inspection")
    issues = []
    for route, evidence in results.items():
        layouts = evidence["layouts"]
        if set(layouts) != {"ltr-640", "ltr-320", "rtl-320"}:
            raise ValueError(f"Missing layout for {route}")
        for layout, values in layouts.items():
            for name in ("overflow", "genericNames", "multipleLabels"):
                if values[name] > 0:
                    issues.append(f"{route} {layout} {name}={values[name]}")
    return issues


def main():
    from playwright.sync_api import sync_playwright

    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    sample = Path("docs/auditoria/evidencias/evolucao/revisao-43.json")
    routes = sorted(set(json.loads(sample.read_bytes())) | {"/showcase/playground"})
    handler = partial(GitHubPagesRequestHandler, directory=str(args.site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server, sync_playwright() as pw:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            browser = pw.chromium.launch()
            page = browser.new_page(locale="pt-BR", has_touch=True, forced_colors="active",
                                    reduced_motion="reduce", viewport={"width": 640, "height": 900})
            page.set_default_timeout(15000)
            results = {}
            for route in routes:
                url = f"http://127.0.0.1:{server.server_port}/Omni.Blazor{route}"
                results[route] = inspect(page, url)
            browser.close()
            args.output.parent.mkdir(exist_ok=True, parents=True)
            args.output.write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")
            print(len(results), "routes checked with emulated touch and forced colors")
            issues = regressions(results)
            if issues:
                raise SystemExit("\n".join(issues))
        finally:
            server.shutdown()
            thread.join()


if __name__ == "__main__":
    main()
