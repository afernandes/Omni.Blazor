"""Measure repeated WASM navigation within one document using Chromium CDP."""
import argparse
import json
from functools import partial
from http.server import ThreadingHTTPServer
from pathlib import Path
from threading import Thread
from time import perf_counter

from playwright.sync_api import sync_playwright
from serve_github_pages import GitHubPagesRequestHandler
from showcase_budgets import evaluate

ROUTES = {"datagrid": "table[role=grid]", "tabs": ".omni-tabs [role=tablist]"}


def measure(page, url, cycles, scenario):
    entry = {"navigation": "tabs", "forms": "tabs", "themes": "tabs"}.get(scenario, scenario)
    page.goto(f"{url}/showcase/{entry}")
    if entry == "tabs":
        page.locator(ROUTES["tabs"]).first.wait_for()
    elif entry == "dialog":
        trigger = page.get_by_role("button", name="Modal pequeno (320px)")
        popup = page.get_by_role("dialog").first
    else:
        trigger = page.locator(".omni-select-trigger").first
        popup = page.locator(".omni-select-option").first
    session = page.context.new_cdp_session(page)
    session.send("Performance.enable")
    origin = page.evaluate("performance.timeOrigin")
    samples = []
    for cycle in range(cycles + 1):
        sample = {"cycle": cycle}
        routes = ROUTES if scenario == "navigation" else {"data-form": ".omni-data-form", "tabs": ROUTES["tabs"]}
        if scenario in ("dialog", "select"):
            start = perf_counter()
            trigger.click()
            popup.wait_for()
            page.keyboard.press("Escape")
            popup.wait_for(state="hidden")
            sample["toggle_ms"] = round((perf_counter() - start) * 1000, 2)
        elif scenario == "themes":
            start = perf_counter()
            page.evaluate("""() => {
                const root = document.documentElement;
                root.dataset.theme = root.dataset.theme === 'dark' ? 'light' : 'dark';
                return getComputedStyle(root).getPropertyValue('--omni-bg');
            }""")
            sample["theme_ms"] = round((perf_counter() - start) * 1000, 2)
        for route, selector in (routes.items() if scenario in ("navigation", "forms") else []):
            start = perf_counter()
            page.evaluate("path => Blazor.navigateTo(path)", f"{url}/showcase/{route}")
            page.locator(selector).first.wait_for()
            page.evaluate("new Promise(r => requestAnimationFrame(() => requestAnimationFrame(() => r(true))))")
            sample[f"{route}_ms"] = round((perf_counter() - start) * 1000, 2)
        if page.evaluate("performance.timeOrigin") != origin:
            raise RuntimeError("Unexpected document reload")
        if scenario != "navigation" and cycle not in (0, cycles) and cycle % 25:
            samples.append(sample)
            continue
        session.send("HeapProfiler.collectGarbage")
        sample.update(session.send("Memory.getDOMCounters"))
        sample["js_bytes"] = session.send("Runtime.getHeapUsage")["usedSize"]
        if scenario == "navigation":
            sample["managed_bytes"] = page.evaluate("DotNet.invokeMethod('Forneria.Demo.Wasm', 'ManagedHeapBytes')")
            sample["managed_allocated"] = page.evaluate("DotNet.invokeMethod('Forneria.Demo.Wasm', 'ManagedAllocatedBytes')")
        samples.append(sample)
    return samples


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("--cycles", type=int, default=250)
    parser.add_argument("--scenario", choices=["navigation", "forms", "themes", "dialog", "select"], default="navigation")
    parser.add_argument("--budgets", type=Path, help="Navigation budget JSON. Requires at least ten cycles.")
    args = parser.parse_args()
    if args.budgets and (args.scenario != "navigation" or args.cycles < 10):
        parser.error("Budget checks require at least 10 navigation cycles")
    if args.cycles < 1:
        parser.error("cycles must be positive")
    handler = partial(GitHubPagesRequestHandler, directory=str(args.site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server, sync_playwright() as pw:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            browser = pw.chromium.launch()
            page = browser.new_page(locale="en-US", reduced_motion="reduce")
            samples = measure(page, f"http://127.0.0.1:{server.server_port}/Omni.Blazor", args.cycles, args.scenario)
            result = {"chromium": browser.version, "warmup": samples[0], "samples": samples[1:]}
            output = Path(f"artifacts/showcase-{args.scenario}.json")
            output.parent.mkdir(exist_ok=True)
            failures = []
            if args.budgets:
                limits = json.loads(args.budgets.read_text(encoding="utf-8"))
                metrics, failures = evaluate(samples[1:], limits)
                result.update(metrics=metrics, limits=limits, exceeded=failures)
            output.write_text(json.dumps(result, indent=2), encoding="utf-8")
            print(samples[0], samples[-1])
            browser.close()
            if failures:
                raise SystemExit("Budget exceeded: " + ", ".join(failures))
        finally:
            server.shutdown()
            thread.join()


if __name__ == "__main__":
    main()
