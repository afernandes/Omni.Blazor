"""Paired form measurements, long retention series and simulated provider latency."""
import json
import sys
from urllib.parse import urlparse

from playwright.sync_api import expect, sync_playwright

from measure import forms, measure


def compare(page, iteration, isolated):
    row = forms(page, 500, inspect=True)
    if isolated and row["rebuilt"]:
        raise AssertionError("Isolated validation rebuilt the form")
    if not isolated and row["rebuilt"] < 500:
        raise AssertionError("Control failed to render the field list")
    print(json.dumps(dict(row, isolated=isolated, iteration=iteration)), flush=True)


def provider(page, delay):
    duration = measure(page, f"#remote-{delay}", "tbody", f"remote-{delay}-1")
    cells = page.locator("#managed-load tbody td").filter(has_text=f"remote-{delay}-")
    expect(cells.first).to_have_text(f"remote-{delay}-1")
    expect(cells.nth(99)).to_have_count(0)
    expect(cells.first).to_be_visible()
    print(json.dumps(dict(delay=delay, duration=duration, visible=cells.count())), flush=True)
    page.locator("#disconnect").click()
    page.locator("#managed-load tbody").wait_for(state="detached")


def main(url, cycles):
    if urlparse(url).hostname not in {"localhost", "127.0.0.1"}:
        raise ValueError("Local benchmark only")
    with sync_playwright() as api:
        browser = api.chromium.launch()
        page = browser.new_page()
        page.on("pageerror", lambda error: print(error, file=sys.stderr))
        page.goto(url + "/__bench/managed")
        page.locator("#managed-load").wait_for()
        for i in range(4):
            compare(page, i, False)
        page.locator("#isolate").click()
        for i in range(cycles):
            compare(page, i, True)
        for delay in (25, 125, 300):
            provider(page, delay)
        browser.close()


if __name__ == "__main__":
    main(sys.argv[1], int(sys.argv[2]))
