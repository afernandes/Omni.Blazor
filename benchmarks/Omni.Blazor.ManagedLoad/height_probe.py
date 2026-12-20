"""Measure logical midpoint error for a known two-height distribution."""
import json
import math
import sys
from urllib.parse import urlparse

from playwright.sync_api import expect, sync_playwright


def midpoint(browser, origin, variable):
    page = browser.new_page()
    try:
        page.goto(origin + "/__bench/managed")
        page.locator("#continuous-100000").click()
        grid = page.locator("#managed-load .omni-grid-scroller")
        first = grid.locator("tr[data-remote-index='0']")
        expect(first).to_be_visible()
        grid.scroll_into_view_if_needed()
        regular = first.bounding_box()["height"]
        # A controlled distribution. Only mounted records receive actual CSS.
        if variable:
            grid.evaluate("""(host, height) => {
                const size = () => {
                    for (const row of host.querySelectorAll('tr[data-remote-index]'))
                        row.style.height = +row.dataset.remoteIndex < 25000 ? height * 3 + 'px' : '';
                };
                new MutationObserver(size).observe(host, {childList: true, subtree: true});
                size();
            }""", regular)
        tall = first.bounding_box()["height"]
        # Warm the regular-height region before asking for an exact midpoint.
        grid.evaluate("el => el.scrollTop = el.scrollHeight")
        expect(grid.locator("tr[data-remote-index='99999']")).to_be_in_viewport(timeout=10000)
        page.wait_for_function("""h => Math.abs(document.querySelector(
            '#managed-load .omni-grid-scroller').scrollHeight - 100000 * h) < 500""", arg=regular)
        grid.evaluate("el => el.scrollTop = (el.scrollHeight - el.clientHeight) / 2")
        page.wait_for_function("""() => [...document.querySelectorAll(
            '#managed-load tr[data-remote-index]')].some(r => +r.dataset.remoteIndex < 90000)""")
        first_visible, viewport = grid.evaluate("""el => {
            const head = Math.max(el.getBoundingClientRect().top,
                el.querySelector('thead th').getBoundingClientRect().bottom);
            const visible = [...el.querySelectorAll('tr[data-remote-index]')].find(
                row => row.getBoundingClientRect().bottom > head + 1);
            return [+visible.dataset.remoteIndex, el.getBoundingClientRect().bottom - head];
        }""")
        pixels = (25_000 * tall + 75_000 * regular - viewport) / 2
        expected = math.floor(min(pixels / tall, 25_000) + max(0, pixels - 25_000 * tall) / regular)
        if not variable and abs(first_visible - expected) > 2:
            raise AssertionError((first_visible, expected))
        print(json.dumps(dict(engine=browser.browser_type.name, variable=variable, regular=regular,
                              tall=tall, expected=expected, observed=first_visible)), flush=True)
    finally:
        page.close()


def main(url):
    if urlparse(url).hostname != "127.0.0.1":
        raise ValueError("Local benchmark only")
    with sync_playwright() as api:
        for engine in (api.chromium, api.firefox, api.webkit):
            browser = engine.launch()
            for variable in (False, True):
                midpoint(browser, url, variable)
            browser.close()


if __name__ == "__main__":
    main(sys.argv[1])
