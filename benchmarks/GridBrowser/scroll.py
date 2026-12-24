"""Frame intervals during diagonal scrolling. Build GridBrowser in Release before running."""
import json
import os
import statistics

from playwright.sync_api import sync_playwright

from operations import OUT, serve


def exercise(browser, url, grid):
    page = browser.new_page(viewport={"width": 1366, "height": 850})
    errors = []
    page.on("pageerror", lambda e: errors.append(str(e)))
    page.goto(url)
    page.click("#collect")
    page.wait_for_selector("output[data-cycle='1']", state="attached")
    page.click("#stress")
    page.click("#" + grid)
    selector = ".omni-grid-scroller" if grid == "omni" else ".rz-data-grid-data"
    page.wait_for_function("""s => {
        const h = document.querySelector(s);
        return h && h.scrollHeight > 100000 && h.scrollWidth > 7000 && h.querySelector('tbody td');
    }""", arg=selector)
    intervals = []
    peaks = []
    for end in (True, False, True, False):
        sample = page.locator(selector).evaluate("""async (host, end) => {
            let last = await new Promise(requestAnimationFrame);
            const frames = [];
            let peak = 0;
            for (let i = 1; i <= 90; i++) {
                const fraction = end ? i / 90 : 1 - i / 90;
                host.scrollTo({left: fraction * (host.scrollWidth - host.clientWidth),
                    top: fraction * (host.scrollHeight - host.clientHeight), behavior:'instant'});
                const now = await new Promise(requestAnimationFrame);
                frames.push(now - last);
                last = now;
                peak = Math.max(peak, host.querySelectorAll("tbody td").length);
            }
            return {frames, peak};
        }""", end)
        intervals.extend(sample["frames"])
        peaks.append(sample["peak"])
        page.wait_for_function("""([s,end]) => {
            const host = document.querySelector(s);
            return [...host.querySelectorAll("tbody td")].some(c =>
                c.textContent.trim() === (end ? '10000' : '1')) &&
                [...host.querySelectorAll("thead th")].some(c =>
                    c.textContent.trim() === (end ? 'N99' : 'N0'));
        }""", arg=[selector, end], timeout=10000)
    assert not errors, errors
    assert 0 < max(peaks) < 5000, peaks
    page.close()
    return dict(frames=len(intervals), medianMs=round(statistics.median(intervals), 2),
                p95Ms=round(sorted(intervals)[341], 2), peakCells=max(peaks))


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    with serve("server") as origin, sync_playwright() as pw:
        browser = pw.chromium.launch(channel=os.getenv("GRID_BROWSER_CHANNEL"))
        results = {}
        for name in ("omni", "radzen"):
            results[name] = exercise(browser, origin, name)
            print(name, results[name], flush=True)
        browser.close()
    (OUT / "scroll.json").write_text(json.dumps(results, indent=2))
