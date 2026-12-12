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

ROUTES = {"datagrid": "table[role=grid]", "tabs": ".omni-tabs [role=tablist]"}


def measure(page, url, cycles):
    page.goto(f"{url}/showcase/tabs")
    page.locator(ROUTES["tabs"]).first.wait_for()
    session = page.context.new_cdp_session(page)
    session.send("Performance.enable")
    origin = page.evaluate("performance.timeOrigin")
    samples = []
    for cycle in range(cycles + 1):
        sample = {"cycle": cycle}
        for route, selector in ROUTES.items():
            start = perf_counter()
            page.evaluate("path => Blazor.navigateTo(path)", f"{url}/showcase/{route}")
            page.locator(selector).first.wait_for()
            page.evaluate("new Promise(r => requestAnimationFrame(() => requestAnimationFrame(() => r(true))))")
            sample[f"{route}_ms"] = round((perf_counter() - start) * 1000, 2)
        if page.evaluate("performance.timeOrigin") != origin:
            raise RuntimeError("Unexpected document reload")
        session.send("HeapProfiler.collectGarbage")
        sample.update(session.send("Memory.getDOMCounters"))
        sample["js_bytes"] = session.send("Runtime.getHeapUsage")["usedSize"]
        samples.append(sample)
    return samples


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("--cycles", type=int, default=250)
    args = parser.parse_args()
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
            samples = measure(page, f"http://127.0.0.1:{server.server_port}/Omni.Blazor", args.cycles)
            result = {"chromium": browser.version, "warmup": samples[0], "samples": samples[1:]}
            output = Path("artifacts/showcase-profile.json")
            output.parent.mkdir(exist_ok=True)
            output.write_text(json.dumps(result, indent=2), encoding="utf-8")
            print(samples[0], samples[-1])
            browser.close()
        finally:
            server.shutdown()
            thread.join()


if __name__ == "__main__":
    main()
