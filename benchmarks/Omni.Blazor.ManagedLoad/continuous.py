"""Exercise continuous loading with independent browser engines and real scrolling."""
import json
import sys
from urllib.parse import urlparse

from playwright.sync_api import expect, sync_playwright


def check(browser, url, total):
    page = browser.new_page()
    errors = []
    page.on("pageerror", lambda error: errors.append(str(error)))
    page.on("console", lambda message: errors.append(message.text[:400]) if message.type == "error" else None)
    page.goto(url + "/__bench/managed")
    page.locator(f"#continuous-{total}").evaluate("button => button.click()")
    grid = page.locator("#managed-load .omni-grid-scroller")
    first = grid.locator('tr[data-remote-index="0"]')
    try:
        expect(first).to_be_visible(timeout=10000)
        grid.scroll_into_view_if_needed()
        expect(grid.locator("table")).to_have_attribute("aria-rowcount", str(total + 1))
        first.locator("td").first.locator("input").evaluate("node => node.click()")
        first.locator(".omni-grid-edit-actions button").evaluate("button => button.click()")
        draft = grid.locator("#remote-draft")
        draft.fill("draft")
        draft.blur()
        grid.evaluate("el => el.scrollTop = el.scrollHeight")
        last = grid.locator(f'tr[data-remote-index="{total - 1}"]')
        expect(last).to_be_in_viewport(timeout=6000)
        expect(draft).to_have_count(0)
        expect(last).to_have_attribute("aria-rowindex", str(total + 1))
        grid.evaluate("el => el.scrollTop = 0")
        expect(draft).to_have_value("draft")
        expect(first.locator("td").first.locator("input")).to_be_checked()
        first.locator(".omni-grid-edit-actions button").last.evaluate("button => button.click()")
        expect(draft).to_have_count(0)
        grid.evaluate("el => el.scrollLeft = el.scrollWidth")
        expect(grid.locator("thead")).to_contain_text("Col 23")
        expect(first.locator(".omni-grid-frozen-left").first).to_be_in_viewport()
        grid.evaluate("el => el.scrollTop = (el.scrollHeight - el.clientHeight) / 2")
        middle = grid.locator(f'tr[data-remote-index="{total // 2}"]')
        expect(middle).to_be_in_viewport()
        count = grid.locator("tr[data-remote-index]").count()
        if not 0 < count < 100 or errors:
            raise AssertionError((count, errors))
        print(json.dumps(dict(engine=browser.browser_type.name, total=total, rows=count)), flush=True)
    except Exception:
        print(errors, file=sys.stderr)
        if grid.count():
            print(grid.evaluate("""el => [el.scrollTop,el.scrollHeight,el.clientHeight,
                Array.from(el.querySelectorAll('tr[data-remote-index]'), tr => tr.dataset.remoteIndex),
                el.querySelector('tbody')?.innerHTML.slice(0,600)]"""), file=sys.stderr)
        raise
    finally:
        page.close()


def main(url, engines):
    if urlparse(url).hostname not in {"localhost", "127.0.0.1"}:
        raise ValueError("Local benchmark only")
    with sync_playwright() as api:
        for engine in engines:
            browser = getattr(api, engine).launch()
            for total in (100_000, 1_000_000):
                check(browser, url, total)
            browser.close()


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2:] or ["chromium"])
