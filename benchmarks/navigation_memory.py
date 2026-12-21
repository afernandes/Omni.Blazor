"""Run after a Release build of Forneria.Demo. Requires Playwright Chromium and dotnet-gcdump."""

import argparse
import os
from pathlib import Path
import socket
import subprocess
import time

from playwright.sync_api import sync_playwright


def sample(page, session, pid, cycle):
    page.wait_for_timeout(350)
    for _ in range(2):
        session.send("HeapProfiler.collectGarbage")
    counters = session.send("Memory.getDOMCounters")
    used = session.send("Runtime.getHeapUsage")["usedSize"]
    alive = page.evaluate("retired.splice(0).filter(r => r.deref()).length")
    print(cycle, counters, "js_bytes", used, "alive", alive, flush=True)
    report = subprocess.run(
        ["dotnet", "gcdump", "report", "-p", str(pid)],
        capture_output=True, text=True, check=True, timeout=90,
    ).stdout.splitlines()
    for line in report:
        if ("GC Heap" in line or "  Omni.Blazor.Components.OmniDataGrid" in line
                or "  Omni.Blazor.Components.OmniPivotGrid" in line
                or "  Omni.Blazor.Components.OmniNumeric" in line
                or "  Omni.Blazor.Components.OmniTextBox" in line
                or "  Microsoft.JSInterop.DotNetObjectReference<" in line):
            print(line.strip(), flush=True)


def measure(url, pid, cycles, grids):
    routes = (("datagrid", "[data-testid=grid-forecast] th[aria-colindex]"),
              ("pivot", ".omni-pivot-chart"), ("textbox", "#text-v1")) if grids else (
                  ("numeric", "[data-omni-numeric-ready=true]"), ("textbox", "#text-v1"))
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        page = browser.new_page()
        page.set_default_timeout(15000)
        page.goto(url + "/showcase/textbox")
        page.wait_for_function("document.activeElement.tagName === 'H1'").dispose()
        session = page.context.new_cdp_session(page)
        page.evaluate("() => { window.retired = [] }")
        for cycle in range(1, cycles + 1):
            for route, selector in routes:
                page.evaluate("url => Blazor.navigateTo(url, false, false)", url + "/showcase/" + route)
                page.wait_for_function("s => !!document.querySelector(s)", arg=selector).dispose()
                if route != "textbox":
                    page.evaluate("s => { retired.push(new WeakRef(document.querySelector(s))) }", selector)
            if cycle in (10, 25, cycles) or cycle % 50 == 0:
                sample(page, session, pid, cycle)
        browser.close()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cycles", type=int, default=300)
    parser.add_argument("--grids", action="store_true")
    args = parser.parse_args()
    if args.cycles < 1:
        parser.error("cycles must be positive")
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    url = f"http://127.0.0.1:{port}"
    host = Path(__file__).resolve().parents[1] / "src/Forneria.Demo/Forneria.Demo"
    proc = subprocess.Popen(
        ["dotnet", "bin/Release/net10.0/Forneria.Demo.dll", "--urls", url],
        cwd=host, env=dict(os.environ, ASPNETCORE_ENVIRONMENT="Development"),
        stdout=subprocess.DEVNULL,
    )
    try:
        for _ in range(100):
            if proc.poll() is not None:
                raise RuntimeError("Demo host exited during startup")
            try:
                socket.create_connection(("127.0.0.1", port), timeout=.5).close()
                break
            except OSError:
                time.sleep(.2)
        else:
            raise TimeoutError("Demo host did not start")
        measure(url, proc.pid, args.cycles, args.grids)
    finally:
        proc.terminate()
        proc.wait()


if __name__ == "__main__":
    main()
