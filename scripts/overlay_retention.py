"""Measure reachability of previously closed overlays in an isolated Chromium page."""
import argparse
import json
from functools import partial
from http.server import ThreadingHTTPServer
from pathlib import Path
from threading import Thread

from serve_github_pages import GitHubPagesRequestHandler


def summarize(samples, cycles):
    if cycles < 10 or [row["cycle"] for row in samples] != [0, cycles // 2, cycles]:
        raise ValueError("Expected a baseline, midpoint and final checkpoint")
    for row in samples:
        if row["tracked"] != row["cycle"] or not 0 <= row["alive"] <= row["tracked"]:
            raise ValueError("Incomplete or inconsistent overlay measurements")
    first, middle, last = samples
    growing_events = sorted(
        key for key, count in last["listeners"].items()
        if count > middle["listeners"].get(key, 0) > first["listeners"].get(key, 0)
    )
    return {
        "growing_events": growing_events,
        "samples": samples,
        "delta": {key: last[key] - first[key] for key in ("nodes", "jsEventListeners", "js_bytes")},
        "growing": bool(growing_events) or last["alive"] > middle["alive"] > 0,
    }


def listener_inventory(session):
    inventory = {}
    group = "overlay-listeners"
    try:
        for target in ("window", "document"):
            remote = session.send("Runtime.evaluate", {"expression": target, "objectGroup": group})
            listeners = session.send("DOMDebugger.getEventListeners", {
                "objectId": remote["result"]["objectId"], "depth": 1,
            })["listeners"]
            for listener in listeners:
                key = f"{target}.{listener['type']}"
                inventory[key] = inventory.get(key, 0) + 1
    finally:
        session.send("Runtime.releaseObjectGroup", {"objectGroup": group})
    return dict(sorted(inventory.items()))


def checkpoint(page, session, references, cycle):
    page.evaluate("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))")
    session.send("HeapProfiler.collectGarbage")
    counters = session.send("Memory.getDOMCounters")
    alive = references.evaluate("""refs => ({
        tracked: refs.length,
        alive: refs.filter(ref => ref.deref() !== undefined).length
    })""")
    return dict(cycle=cycle, **alive, **counters, listeners=listener_inventory(session),
                js_bytes=session.send("Runtime.getHeapUsage")["usedSize"])


def control(browser):
    """Measure the same Playwright gestures without loading Blazor or the library."""
    page = browser.new_page()
    session = page.context.new_cdp_session(page)
    try:
        page.set_content("<button>Control</button>")
        samples = []
        for cycle in range(21):
            button = page.get_by_role("button")
            button.click()
            if cycle:
                button.evaluate("element => Boolean(new WeakRef(element).deref())")
            page.keyboard.press("Escape")
            if cycle in (0, 10, 20):
                samples.append(listener_inventory(session))
        return samples
    finally:
        session.detach()
        page.close()


def measure(page, url, mode, cycles):
    page.goto(f"{url}/showcase/{'dialog' if mode == 'dialog' else 'playground'}")
    if mode == "dialog":
        trigger = page.get_by_role("button", name="Modal pequeno (320px)")
        popup = page.get_by_role("dialog").first
    else:
        panel = page.get_by_test_id("catalog-playground")
        panel.get_by_role("combobox", name="Componente", exact=True).select_option("OmniBottomSheet")
        trigger = panel.locator(".preview").get_by_role("button", name="Ver detalhes")
        popup = page.locator("[data-omni-sheet]")
    return measure_cycles(page, trigger, popup, cycles)


def measure_cycles(page, trigger, popup, cycles, *, ready=None, warmup=0):
    trigger.wait_for()
    session = page.context.new_cdp_session(page)
    references = page.evaluate_handle("[]")
    samples = []
    try:
        for cycle in range(-warmup, cycles + 1):
            trigger.click()
            popup.wait_for()
            if ready is not None:
                ready.wait_for(state="attached")
            if cycle > 0:
                popup.evaluate("(element, refs) => refs.push(new WeakRef(element))", references)
            elif warmup:
                # Initialize Playwright's element evaluation world before the baseline.
                popup.evaluate("element => Boolean(new WeakRef(element).deref())")
            page.keyboard.press("Escape")
            popup.wait_for(state="detached")
            if cycle in (0, cycles // 2, cycles):
                samples.append(checkpoint(page, session, references, cycle))
    finally:
        references.dispose()
        session.detach()
    return summarize(samples, cycles)


def main():
    from playwright.sync_api import sync_playwright

    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cycles", type=int, default=100)
    args = parser.parse_args()
    if not 10 <= args.cycles <= 5000:
        parser.error("Choose 10 to 5000 cycles")
    handler = partial(GitHubPagesRequestHandler, directory=str(args.site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server, sync_playwright() as pw:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            browser = pw.chromium.launch()
            result = {"chromium": browser.version, "cycles": args.cycles, "control": control(browser)}
            for mode in ("dialog", "sheet"):
                page = browser.new_page(locale="pt-BR", reduced_motion="reduce")
                result[mode] = measure(page, f"http://127.0.0.1:{server.server_port}/Omni.Blazor", mode, args.cycles)
                page.close()
            browser.close()
        finally:
            server.shutdown()
            thread.join()
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    return int(any(result[mode]["growing"] for mode in ("dialog", "sheet")))


if __name__ == "__main__":
    raise SystemExit(main())
