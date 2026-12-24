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


def heap_by_type(session):
    # Aggregate in memory. Never write DOM strings or the raw snapshot to disk.
    chunks = []

    def append(event):
        chunks.append(event["chunk"])

    session.on("HeapProfiler.addHeapSnapshotChunk", append)
    try:
        session.send("HeapProfiler.takeHeapSnapshot", {"reportProgress": False})
    finally:
        session.remove_listener("HeapProfiler.addHeapSnapshotChunk", append)
    snapshot = json.loads("".join(chunks))
    meta = snapshot["snapshot"]["meta"]
    fields = meta["node_fields"]
    types = meta["node_types"][fields.index("type")]
    totals = dict.fromkeys(types, 0)
    native = {}
    nodes = snapshot["nodes"]
    for pos in range(0, len(nodes), len(fields)):
        kind = types[nodes[pos + fields.index("type")]]
        size = nodes[pos + fields.index("self_size")]
        totals[kind] += size
        if kind == "native":
            name = snapshot["strings"][nodes[pos + fields.index("name")]]
            # Only report known engine categories. DOM text and application data stay local.
            category = next((key for key in ("JSArrayBufferData", "HTML", "CSS", "DOM", "Event",
                                              "Layout", "Style", "Text", "Document", "Node", "V8")
                             if key in name), "other")
            native[category] = native.get(category, 0) + size
    assert sum(native.values()) == totals.get("native", 0)
    return totals, native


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
    if name == "omni":
        page.evaluate("""() => {
            window.detachedHosts = [];
            window.gridSignals = [];
            const add = EventTarget.prototype.addEventListener;
            EventTarget.prototype.addEventListener = function(type, handler, options) {
                if (type === 'paste' && options?.signal && this.matches?.('.omni-grid-scroller'))
                    gridSignals.push(new WeakRef(options.signal));
                return add.call(this, type, handler, options);
            };
        }""")
    if window:
        page.locator("#window").click()
    cycles = max(105, int(os.getenv("GRID_CYCLES", "105")))
    for i in range(cycles):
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
        if name == "omni":
            page.locator(".omni-grid-scroller").evaluate("e => detachedHosts.push(new WeakRef(e))")
        page.locator("#remove").evaluate("e => e.click()")
        page.wait_for_selector("section table", state="detached", timeout=5000)
        if i in (4, 24, 54, 104, cycles - 1) or i % 100 == 99:
            for offset in (2, 3):
                page.locator("#collect").evaluate("e => e.click()")
                page.wait_for_selector(f"output[data-cycle='{2*len(memory)+offset}']", state="attached")
                if offset == 2:
                    immediate = int(page.locator("output").get_attribute("data-live"))
            session.send("HeapProfiler.collectGarbage")
            counters = session.send("Memory.getDOMCounters")
            output = page.locator("output")
            lifecycle = {}
            if name == "omni":
                lifecycle = page.evaluate("""() => ({
                    hosts: detachedHosts.filter(r => r.deref()).length,
                    registered: gridSignals.length,
                    active: gridSignals.filter(r => r.deref()?.aborted === false).length
                })""")
                assert lifecycle["active"] == 0 and lifecycle["hosts"] <= 1, lifecycle
                page.evaluate("() => { detachedHosts.length = 0; gridSignals.length = 0; }")
            if os.getenv("GRID_HEAP") and i in (4, 54, cycles - 1):
                lifecycle["heapByType"], lifecycle["nativeBytes"] = heap_by_type(session)
            memory.append(dict(cycle=i+1, immediate=immediate, **lifecycle, live=int(output.get_attribute("data-live")),
                               managed=int(output.get_attribute("data-bytes")),
                               js=int(session.send("Runtime.getHeapUsage")["usedSize"]), **counters))
    if name == "omni" and window:
        assert sum(m["registered"] for m in memory) > 0, memory
    assert not errors, errors
    page.close()
    assert max(m["live"] for m in memory) <= (0 if name == "omni" else 2), memory
    assert memory[-1]["nodes"] <= memory[1]["nodes"] + 100, memory
    return dict(grid=name, window=window, medianMs=round(statistics.median(samples), 2),
                p95Ms=round(sorted(samples)[(95 * len(samples) - 1) // 100], 2), cells=sorted(set(mounted)), memory=memory)


def stress(browser, origin):
    page = browser.new_page(viewport={"width": 1366, "height": 850})
    errors = []
    page.on("pageerror", lambda error: errors.append(str(error)))
    page.set_default_timeout(10000)
    page.goto(origin)
    page.locator("#collect").click()
    page.wait_for_selector("output[data-cycle='1']", state="attached")
    page.locator("#stress").click()
    page.locator("#omni").click()
    host = page.locator(".omni-grid-scroller")
    host.wait_for()
    peak = 0
    for end in [False, True] * 25:
        host.evaluate("""(e,end) => e.scrollTo({left:end ? e.scrollWidth : 0,
                         top:end ? e.scrollHeight : 0, behavior:'instant'})""", end)
        page.wait_for_function("""end => {
            const cell = document.querySelector('tbody td[aria-colindex="' + (end ? 100 : 1) + '"]');
            return cell && [...document.querySelectorAll('tbody td[aria-colindex="' + (end ? 100 : 1) + '"]')]
                .some(c => c.textContent.trim() === (end ? '10000' : '1')
                    && document.getElementById(c.headers)?.textContent.trim() === (end ? 'N99' : 'N0'));
        }""", arg=end)
        peak = max(peak, host.locator("tbody td[aria-colindex]").count())
    assert 0 < peak < 5000, peak
    assert not errors, errors
    page.close()
    return dict(moves=50, peakCells=peak)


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
            browser = pw.chromium.launch(channel=os.getenv("GRID_BROWSER_CHANNEL"))
            if os.getenv("GRID_STRESS"):
                print(json.dumps(stress(browser, origin)))
            else:
                print(json.dumps([measure(browser, origin, grid, window)
                                  for window in (False, True) for grid in (["omni"] if os.getenv("GRID_OMNI_ONLY") else ["omni", "radzen"])], indent=2))
            browser.close()
    finally:
        host.terminate()
        host.wait(timeout=10)


if __name__ == "__main__":
    main()
