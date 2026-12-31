"""Compare two prepared WebAssembly sites with Playwright Chromium and CDP."""
import argparse
import json
import statistics
from contextlib import contextmanager
from functools import partial
from http.server import ThreadingHTTPServer
from pathlib import Path
from threading import Thread

from playwright.sync_api import sync_playwright

from overlay_retention import checkpoint, summarize
from serve_github_pages import GitHubPagesRequestHandler


@contextmanager
def serve(path):
    handler = partial(GitHubPagesRequestHandler, directory=str(path.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            yield f"http://127.0.0.1:{server.server_port}/Omni.Blazor/showcase"
        finally:
            server.shutdown()
            thread.join()


def open_page(browser, origin, route):
    page = browser.new_page(locale="pt-BR", reduced_motion="reduce", viewport={"width": 1366, "height": 850})
    page.goto(f"{origin}/{route}")
    page.wait_for_function("document.activeElement?.tagName === 'H1'")
    return page


def branches(browser, url, cycles):
    page = open_page(browser, url, "panel-menu")
    menu = page.locator("nav.omni-panel-menu[aria-label=Cadastros]").first
    toggle = menu.get_by_role("button", name="Cadastros")
    group = menu.locator(".omni-panel-menu-children")
    session = page.context.new_cdp_session(page)
    refs = page.evaluate_handle("[]")
    samples = []
    try:
        toggle.press("ArrowRight")
        # A frame is enough to apply the local WASM event without waiting for a missing element.
        page.evaluate("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))")
        expanded = toggle.get_attribute("aria-expanded") == "true" and group.count() == 1
        if group.count():
            toggle.click()
            group.wait_for(state="detached")
        for cycle in range(-4, cycles + 1):
            toggle.click()
            group.wait_for()
            if cycle > 0:
                group.evaluate("(el, refs) => refs.push(new WeakRef(el))", refs)
            else:
                group.evaluate("el => Boolean(new WeakRef(el).deref())")
            toggle.click()
            group.wait_for(state="detached")
            if cycle in (0, cycles // 2, cycles):
                samples.append(checkpoint(page, session, refs, cycle))
        return {"arrow_expanded": expanded, "retention": summarize(samples, cycles)}
    finally:
        refs.dispose()
        session.detach()
        page.close()


def tab_retention(browser, url, cycles):
    page = open_page(browser, url, "tabs")
    bar = page.locator(".omni-tabs-bar").first
    buttons = bar.get_by_role("tab")
    first = page.locator(".omni-tabs").filter(has=page.get_by_role("tab", name="Detalhes")).first
    content = first.locator('[role="tabpanel"]').first.locator("p").first
    session = page.context.new_cdp_session(page)
    refs = page.evaluate_handle("[]")
    samples = []
    try:
        for cycle in range(-4, cycles + 1):
            content.wait_for()
            if cycle > 0:
                content.evaluate("(el, refs) => refs.push(new WeakRef(el))", refs)
            else:
                content.evaluate("el => Boolean(new WeakRef(el).deref())")
            buttons.nth(1).click()
            content.wait_for(state="detached")
            buttons.first.click()
            content.wait_for()
            if cycle in (0, cycles // 2, cycles):
                samples.append(checkpoint(page, session, refs, cycle))
        return summarize(samples, cycles)
    finally:
        refs.dispose()
        session.detach()
        page.close()


def features(browser, url):
    page = open_page(browser, url, "breadcrumb")
    try:
        crumbs = page.locator(".omni-breadcrumb").first
        current = crumbs.locator('[aria-current="page"]').count()
        hidden = crumbs.locator('.omni-breadcrumb-sep[aria-hidden="true"]').count()
        return {"current": current, "hidden_separators": hidden}
    finally:
        page.close()


KEYS = """
(bar, count) => {
    const items = Array.from(bar.querySelectorAll('[role="tab"]'));
    items[0].focus();
    const start = performance.now();
    for (let i = 0; i < count; i++) {
        document.activeElement.dispatchEvent(new KeyboardEvent('keydown', {
            key: 'ArrowLeft', bubbles: true, cancelable: true
        }));
    }
    return [performance.now() - start, items.indexOf(document.activeElement)];
}
"""


def tabs(browser, origins):
    results = {}
    bars = {}
    try:
        for label, url in origins.items():
            page = open_page(browser, url, "tabs")
            bar = page.locator('.omni-tabs-bar').first
            bars[label] = bar
            overflow = bar.evaluate("""el => {
                el.dir = 'rtl';
                el.style.width = '180px';
                return {mode: getComputedStyle(el).overflowX, content: el.scrollWidth, width: el.clientWidth};
            }""")
            _, index = bar.evaluate(KEYS, 1)
            bar.evaluate(KEYS, 20)
            results[label] = {"overflow": overflow, "rtl_arrow_left_index": index, "ms_per_50": []}
        for i in range(10):
            for label in list(bars)[::1 if i % 2 else -1]:
                bar = bars[label]
                bar.page.bring_to_front()
                ms, _ = bar.evaluate(KEYS, 50)
                results[label]["ms_per_50"].append(round(ms, 3))
        for data in results.values():
            data["median_ms"] = round(statistics.median(data["ms_per_50"]), 3)
        return results
    finally:
        for bar in bars.values():
            bar.page.close()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("baseline", type=Path)
    parser.add_argument("current", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cycles", type=int, default=200)
    args = parser.parse_args()
    if not 10 <= args.cycles <= 5000:
        parser.error("Choose 10 to 5000 cycles")
    with sync_playwright() as pw, serve(args.baseline) as base, serve(args.current) as current:
        browser = pw.chromium.launch()
        origins = {"OV42": base, "NV06": current}
        result = {"chromium": browser.version, "cycles": args.cycles, "tabs": tabs(browser, origins)}
        for label, url in origins.items():
            result[label] = {
                "breadcrumb": features(browser, url),
                "menu": branches(browser, url, args.cycles),
                "tab_retention": tab_retention(browser, url, args.cycles),
            }
        browser.close()
    args.output.write_bytes((json.dumps(result, indent=2) + "\n").encode())
    data = result["NV06"]["menu"]
    if not data["arrow_expanded"]:
        raise SystemExit("Check directional keys in the inline menu")
    for profile in (data["retention"], result["NV06"]["tab_retention"]):
        if profile["growing"] or any(row["alive"] for row in profile["samples"]):
            raise SystemExit("Check retained navigation elements")
    if result["tabs"]["NV06"]["rtl_arrow_left_index"] != 1 or result["NV06"]["breadcrumb"]["current"] != 1:
        raise SystemExit("Check tab direction or breadcrumb semantics")


if __name__ == "__main__":
    main()
