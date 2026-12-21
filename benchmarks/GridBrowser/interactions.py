"""Release Forneria.Demo, Chromium via Playwright, and psutil. Timings include driver round trips."""
import json
import os
from pathlib import Path
import socket
import statistics
import subprocess
import time
import urllib.request

import psutil
from playwright.sync_api import expect, sync_playwright


def measure(page, pid):
    session = page.context.new_cdp_session(page)
    session.send("Performance.enable")
    server = psutil.Process(pid)
    host = page.get_by_test_id("grid-forecast").locator(".omni-grid-scroller")
    host.scroll_into_view_if_needed()
    expect(host.locator('th[aria-colindex="1"]')).to_have_count(1)
    first = host.locator("tbody tr").first
    action = first.locator(".omni-grid-edit-actions button").first
    number = host.locator(".omni-grid-filter-row input").first
    errors = []
    page.on("pageerror", lambda error: errors.append(str(error)))

    def counters():
        metrics = {m["name"]: m["value"] for m in session.send("Performance.getMetrics")["metrics"]}
        cpu = server.cpu_times()
        return cpu.user + cpu.system, metrics["TaskDuration"]

    def scroll(i):
        end = i % 2 == 0
        host.evaluate(" (e,end) => e.scrollLeft = end ? e.scrollWidth : 0", end)
        index = 100 if end else 1
        expect(host.locator(f'th[aria-colindex="{index}"]')).to_have_count(1)

    def edit(i):
        value = "Item " + str(i)
        action.evaluate("e => e.click()")
        editor = first.locator("input").first
        editor.fill(value)
        editor.blur()
        action.evaluate("e => e.click()")
        expect(first).to_contain_text(value)

    def filter_rows(i):
        number.fill("1" if i % 2 == 0 else "")
        number.blur()
        expect(host.locator("tbody tr")).to_have_count(1 if i % 2 == 0 else 2)

    results = {}
    for operation in (scroll, edit, filter_rows):
        for i in range(4):
            operation(i)
        samples = []
        cpu, tasks = counters()
        for i in range(30):
            start = time.perf_counter()
            operation(i)
            samples.append((time.perf_counter() - start) * 1000)
        after_cpu, after_tasks = counters()
        results[operation.__name__] = dict(samples=len(samples), medianMs=round(statistics.median(samples), 2),
            p95Ms=round(sorted(samples)[28], 2), serverCpuMs=round((after_cpu - cpu) * 1000, 2),
            rendererTaskMs=round((after_tasks - tasks) * 1000, 2))
    assert not errors, errors
    return results


def main():
    root = Path(__file__).resolve().parents[2] / "src/Forneria.Demo/Forneria.Demo"
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        url = "http://127.0.0.1:" + str(sock.getsockname()[1])
    proc = subprocess.Popen(["dotnet", "bin/Release/net10.0/Forneria.Demo.dll", "--urls", url],
        cwd=root, env=dict(os.environ, ASPNETCORE_ENVIRONMENT="Development"), stdout=subprocess.DEVNULL)
    try:
        for _ in range(100):
            try:
                with urllib.request.urlopen(url, timeout=3):
                    break
            except OSError:
                if proc.poll() is not None:
                    raise
                time.sleep(.2)
        with sync_playwright() as playwright:
            browser = playwright.chromium.launch()
            page = browser.new_page(viewport={"width": 1366, "height": 850})
            page.goto(url + "/showcase/datagrid")
            page.wait_for_function("document.querySelector('[data-testid=grid-forecast] .omni-grid-scroller')?.style.getPropertyValue('--omni-grid-head-size')")
            print(json.dumps(measure(page, proc.pid), indent=2))
            browser.close()
    finally:
        proc.terminate()
        proc.wait(timeout=10)


if __name__ == "__main__":
    main()
