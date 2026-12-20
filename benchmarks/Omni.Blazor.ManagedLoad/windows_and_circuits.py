"""Compare the bounded grid with remote windows and exercise concurrent Server circuits."""
import json
import sys
from urllib.parse import urlparse

from playwright.sync_api import expect, sync_playwright

from measure import measure, released, sample


def open_page(browser, url):
    page = browser.new_page()
    page.goto(url + "/__bench/managed")
    page.locator("#managed-load").wait_for()
    return page


def windows(page):
    measure(page, "#remote-25", "tbody", "remote-25-1")
    cells = page.locator("#managed-load tbody td").filter(has_text="remote-25-")
    expect(cells.first).to_have_text("remote-25-1")
    expect(cells.nth(99)).to_have_count(0)
    page.locator("#managed-load tbody").evaluate("""body => {
        let el = body.parentElement;
        while (el && !/(auto|scroll)/.test(getComputedStyle(el).overflowY)) el = el.parentElement;
        if (!el || el.scrollHeight <= el.clientHeight) throw Error('Missing scroll viewport');
        el.scrollTop = el.scrollHeight;
    }""")
    expect(cells.last).to_have_text("remote-25-1000")
    page.locator("#disconnect").click()
    page.locator("#managed-load tbody").wait_for(state="detached")

    measure(page, "#windows", '[data-row="1"]')
    viewport = page.locator("#window-scroll")
    for position, expected in ((0.5, 50000), (1, 100000), (0, 1)):
        viewport.evaluate("(el, fraction) => el.scrollTop = el.scrollHeight * fraction", position)
        expect(viewport.locator(f'[data-row="{expected}"]')).to_have_count(1)
        count = viewport.locator("[data-row]").count()
        if not 0 < count < 100:
            raise AssertionError(f"Unexpected remote window size {count}")
        print(json.dumps(dict(row=expected, mounted=count)), flush=True)


def circuits(browser, url, cycles):
    pages = [open_page(browser, url) for _ in range(4)]
    instances = [p.locator("#managed-load").get_attribute("data-instance") for p in pages]
    if None in instances or len(set(instances)) != len(pages):
        raise AssertionError("Expected four independent component instances")
    for cycle in range(cycles):
        before, _ = sample(pages[0])
        for p in pages:
            p.locator("#size-500").evaluate("button => button.click()")
        for i, p in enumerate(pages):
            p.locator("#field-500").wait_for()
            p.locator("#field-1").fill(f"{cycle}-{i}")
            p.locator("#field-1").blur()
        mounted, _ = sample(pages[0])
        for i, p in enumerate(pages):
            measure(p, "#validate", '#errors[data-pass="1"]')
            expect(p.locator("#errors")).to_have_text("499")
            expect(p.locator("#field-1")).to_have_value(f"{cycle}-{i}")
            expect(p.locator("#managed-load")).to_have_attribute("data-instance", instances[i])
        for p in pages:
            p.locator("#release").evaluate("button => button.click()")
        for p in pages:
            p.locator("#field-500").wait_for(state="detached")
            released(p)
        after, _ = sample(pages[0])
        print(json.dumps(dict(cycle=cycle, circuits=len(pages), before=before, mounted=mounted, after=after)), flush=True)


def main(url, host, cycles="10"):
    if urlparse(url).hostname not in {"127.0.0.1", "localhost"} or host not in {"server", "wasm"}:
        raise ValueError("Expected a local benchmark and server or wasm")
    with sync_playwright() as api:
        browser = api.chromium.launch()
        if host == "server":
            if int(cycles) < 1:
                raise ValueError("Expected at least one cycle")
            circuits(browser, url, int(cycles))
        windows(open_page(browser, url))
        browser.close()


if __name__ == "__main__":
    main(*sys.argv[1:])
