"""Profile the two prepared WebAssembly sites with Playwright Chromium and CDP."""
import json
from argparse import ArgumentParser
from functools import partial
from http.server import ThreadingHTTPServer
from pathlib import Path
from threading import Thread

from playwright.sync_api import expect, sync_playwright

from overlay_retention import checkpoint, summarize
from serve_github_pages import GitHubPagesRequestHandler


def measure(page, url, mode, cycles):
    page.goto(f"{url}/showcase/{mode}")
    if mode == "tooltip":
        trigger = page.locator('[data-omni-tooltip-key="publish"]')
        panel = page.get_by_role("tooltip")
    else:
        trigger = page.get_by_role("button", name="Mais opções para Marina Costa")
        panel = page.locator(".omni-context-menu")
        branch = page.get_by_role("menuitem", name="Compartilhar")
        command = page.get_by_role("menuitem", name="Preparar e-mail")
    trigger.wait_for()
    session = page.context.new_cdp_session(page)
    refs = page.evaluate_handle("[]")
    samples = []
    try:
        for cycle in range(-4, cycles + 1):
            if mode == "tooltip":
                trigger.focus()
                expect(panel).to_contain_text("Conclua a revisão")
                expect(trigger).to_have_attribute("aria-describedby", panel.get_attribute("id"))
            else:
                trigger.press("Enter")
                branch.press("ArrowRight")
                expect(command).to_be_focused()
                page.keyboard.press("Escape")
                expect(branch).to_be_focused()
            if cycle > 0:
                panel.evaluate("(el, refs) => refs.push(new WeakRef(el))", refs)
            else:
                panel.evaluate("el => Boolean(new WeakRef(el).deref())")
            page.keyboard.press("Escape")
            panel.wait_for(state="detached")
            expect(trigger).to_be_focused()
            if mode == "tooltip":
                expect(page.locator('[data-omni-tooltip-key="publish"][aria-describedby]')).to_have_count(0)
                trigger.blur()
            if cycle in (0, cycles // 2, cycles):
                samples.append(checkpoint(page, session, refs, cycle))
        return summarize(samples, cycles)
    finally:
        refs.dispose()
        session.detach()


def profile(browser, site, cycles):
    handler = partial(GitHubPagesRequestHandler, directory=str(site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    results = {}
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            for mode in ("tooltip", "context-menu"):
                page = browser.new_page(locale="pt-BR", reduced_motion="reduce")
                try:
                    url = f"http://127.0.0.1:{server.server_port}/Omni.Blazor"
                    results[mode] = measure(page, url, mode, cycles)
                    print(site.parent.name, mode, results[mode]["delta"], flush=True)
                finally:
                    page.close()
        finally:
            server.shutdown()
            thread.join()
    return results


def main():
    parser = ArgumentParser()
    parser.add_argument("baseline", type=Path)
    parser.add_argument("current", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cycles", type=int, default=200)
    args = parser.parse_args()
    if not 10 <= args.cycles <= 5000:
        parser.error("Choose 10 to 5000 cycles")
    with sync_playwright() as pw:
        browser = pw.chromium.launch()
        result = {"chromium": browser.version, "cycles": args.cycles}
        for label, site in (("OV36", args.baseline), ("OV42", args.current)):
            result[label] = profile(browser, site, args.cycles)
        browser.close()
    args.output.write_bytes((json.dumps(result, indent=2) + "\n").encode())
    for name, data in result["OV42"].items():
        if data["growing"] or data["samples"][-1]["alive"]:
            raise SystemExit(f"Inspect retained nodes or listeners in {name}")


if __name__ == "__main__":
    main()
