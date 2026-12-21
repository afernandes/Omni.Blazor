"""Use after dotnet build -c Release. Requires Python Playwright with Chromium."""
import json
import os
from pathlib import Path
import socket
import statistics
import subprocess
import time
import urllib.request

from playwright.sync_api import sync_playwright


def measure(browser, origin, name, window):
    page = browser.new_page(viewport={"width": 1366, "height": 850})
    session = page.context.new_cdp_session(page)
    errors = []
    page.on("pageerror", lambda error: errors.append(str(error)))
    page.set_default_timeout(10000)
    page.goto(origin)
    page.wait_for_function("() => window.Blazor && document.querySelector('output')")
    page.locator("#collect").click()
    page.wait_for_selector("output[data-cycle='1']", state="attached", timeout=5000)
    samples, memory, mounted = [], [], []
    if window:
        page.locator("#window").click()
    for i in range(105):
        result = page.evaluate("""name => new Promise((resolve, reject) => {
            const root = document.querySelector('section');
            const start = performance.now();
            const timeout = setTimeout(() => reject('mount timeout'), 5000);
            const probe = () => {
                const rows = root.querySelectorAll('tbody tr');
                if (rows.length !== 50 || !rows[0].querySelector('td')) return requestAnimationFrame(probe);
                requestAnimationFrame(() => requestAnimationFrame(() => {
                    clearTimeout(timeout);
                    resolve([performance.now() - start, rows[0].querySelectorAll('td').length]);
                }));
            };
            document.getElementById(name).click();
            requestAnimationFrame(probe);
        })""", name)
        if i >= 5:
            samples.append(result[0])
            mounted.append(result[1])
        page.locator("#remove").evaluate("e => e.click()")
        page.wait_for_selector("section table", state="detached", timeout=5000)
        if i in (4, 24, 54, 104):
            page.locator("#collect").evaluate("e => e.click()")
            page.wait_for_selector(f"output[data-cycle='{len(memory)+2}']", state="attached")
            session.send("HeapProfiler.collectGarbage")
            counters = session.send("Memory.getDOMCounters")
            output = page.locator("output")
            memory.append(dict(cycle=i+1, live=int(output.get_attribute("data-live")),
                               managed=int(output.get_attribute("data-bytes")),
                               js=int(session.send("Runtime.getHeapUsage")["usedSize"]), **counters))
    assert not errors, errors
    page.close()
    return dict(grid=name, window=window, medianMs=round(statistics.median(samples), 2),
                p95Ms=round(sorted(samples)[94], 2), cells=sorted(set(mounted)), memory=memory)


def main():
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        origin = f"http://127.0.0.1:{sock.getsockname()[1]}"
    host = subprocess.Popen(["dotnet", "bin/Release/net10.0/GridBrowser.dll", "--urls", origin],
                            cwd=Path(__file__).parent, env={**os.environ, "ASPNETCORE_ENVIRONMENT": "Development"},
                            stdout=subprocess.DEVNULL)
    try:
        for _ in range(80):
            try:
                with urllib.request.urlopen(origin, timeout=2):
                    break
            except OSError:
                if host.poll() is not None:
                    raise
                time.sleep(0.2)
        with sync_playwright() as pw:
            browser = pw.chromium.launch()
            print(json.dumps([measure(browser, origin, grid, window) for window in (False, True) for grid in ("omni", "radzen")], indent=2))
            browser.close()
    finally:
        host.terminate()
        host.wait(timeout=10)


if __name__ == "__main__":
    main()
