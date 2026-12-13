"""Compare isolated showcase controls against reviewed Windows Chromium baselines."""
import argparse
from functools import partial
from http.server import ThreadingHTTPServer
from io import BytesIO
from pathlib import Path
from threading import Thread

from PIL import Image, ImageChops
from playwright.sync_api import sync_playwright
from serve_github_pages import GitHubPagesRequestHandler

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / "test/visual/chromium"
OUTPUT = ROOT / "artifacts/visual"
CASES = {
    "tabs": ".omni-tabs [role=tablist]",
    "slider-rating": ".omni-rating[role=slider]",
    "progress-circular": ".omni-progress-circular[role=progressbar]",
    "splitter": ".omni-splitter [role=separator]",
}
PROFILES = [
    ("light", "comfortable", "ltr", 1366),
    ("dark", "compact", "rtl", 390),
    ("light", "spacious", "rtl", 820),
]


def compare(name, data, update):
    reference = BASE / f"{name}.png"
    actual = Image.open(BytesIO(data)).convert("RGB")
    if actual.getcolors(maxcolors=1) is not None:
        raise ValueError(f"{name} captured only a single color")
    if update:
        reference.parent.mkdir(parents=True, exist_ok=True)
        reference.write_bytes(data)
        return True
    actual.save(OUTPUT / f"{name}-actual.png")
    if not reference.exists():
        print(f"Missing reference: {name}")
        return False
    expected = Image.open(reference).convert("RGB")
    expected.save(OUTPUT / f"{name}-expected.png")
    if expected.size != actual.size:
        print(f"{name}: {expected.size} -> {actual.size}")
        return False
    diff = ImageChops.difference(expected, actual)
    r, g, b = diff.split()
    mask = ImageChops.lighter(ImageChops.lighter(r, g), b).point(lambda x: 255 if x > 16 else 0)
    ratio = mask.histogram()[255] / (actual.width * actual.height)
    mask.save(OUTPUT / f"{name}-diff.png")
    print(f"{name}: {ratio:.3%} changed")
    return ratio <= 0.005


def capture(page, url, update):
    results = []
    for route, selector in CASES.items():
        page.goto(f"{url}/showcase/{route}")
        control = page.locator(selector).first
        control.wait_for()
        page.evaluate("document.fonts.ready.then(() => true)")
        for theme, density, direction, width in PROFILES:
            page.set_viewport_size({"width": width, "height": 900})
            page.evaluate("""([theme,density,dir]) => {
                const root = document.documentElement;
                Object.assign(root.dataset, {theme,density});
                root.dir = dir;
            }""", [theme, density, direction])
            control.evaluate("e => e.scrollIntoView({block:'center', behavior:'instant'})")
            if route == "tabs":
                control.get_by_role("tab").first.focus()
            elif route == "splitter":
                page.mouse.move(1, 1)
                control.focus()
                page.wait_for_function("""() => {
                    const bar = document.querySelector('.omni-splitter-bar');
                    return bar && !bar.matches(':hover') && !bar.getAnimations({subtree:true}).length;
                }""")
            else:
                control.hover()
            name = f"{route}-{theme}-{density}-{direction}-{width}"
            previous = None
            for _ in range(8):
                data = control.screenshot(animations="disabled", caret="hide")
                if previous == data:
                    break
                previous = data
            else:
                raise RuntimeError(f"Unstable control: {name}")
            results.append(compare(name, data, update))
    return all(results)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("--update", action="store_true")
    args = parser.parse_args()
    OUTPUT.mkdir(parents=True, exist_ok=True)
    handler = partial(GitHubPagesRequestHandler, directory=str(args.site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server, sync_playwright() as pw:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            browser = pw.chromium.launch()
            page = browser.new_page(locale="en-US", reduced_motion="reduce", timezone_id="UTC")
            page.set_default_timeout(15000)
            ok = capture(page, f"http://127.0.0.1:{server.server_port}/Omni.Blazor", args.update)
            browser.close()
            return 0 if ok else 1
        finally:
            server.shutdown()
            thread.join()


if __name__ == "__main__":
    raise SystemExit(main())
