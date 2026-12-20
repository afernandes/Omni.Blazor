"""Measure rendered Omni controls on the opt-in local benchmark route."""
import json
import sys
from urllib.parse import urlparse

from playwright.sync_api import sync_playwright


def measure(page, selector, condition, expected=None):
    return page.evaluate("""([selector, condition, expected]) => new Promise((resolve, reject) => {
        const root = document.getElementById('managed-load');
        const observer = new MutationObserver(check);
        const timeout = setTimeout(() => {
            observer.disconnect();
            reject(new Error(condition + ' was not rendered'));
        }, 15000);
        function check() {
            const node = root.querySelector(condition);
            if (!node || (expected !== null && !node.textContent.includes(expected))) return;
            observer.disconnect();
            clearTimeout(timeout);
            resolve(performance.now() - start);
        }
        observer.observe(root, {attributes:true, subtree:true, characterData:true, childList:true});
        const start = performance.now();
        document.querySelector(selector).click();
        check();
    })""", [selector, condition, expected])


def sample(page):
    result = page.locator("#sample-data")
    revision = int(result.get_attribute("data-round")) + 1
    measure(page, "#sample", f'#sample-data[data-round="{revision}"]')
    return int(result.inner_text()), int(result.get_attribute("data-live"))


def released(page):
    immediate, live = sample(page)
    # Record how long transient references last across render batches.
    for checks in range(2, 6):
        page.evaluate("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))")
        after, live = sample(page)
        if not live:
            return immediate, after, live, checks
    raise AssertionError(f"{live} components still alive after five samples")


def forms(page, size, inspect=False):
    before, _ = sample(page)
    render = measure(page, f"#size-{size}", f"#field-{size}")
    if page.locator("#managed-load input[id^=field-]").count() != size:
        raise AssertionError("Missing fields")
    mounted, _ = sample(page)

    def built():
        return int(page.locator("#built").get_attribute("data-count"))

    start = built() if inspect else 0
    validate = measure(page, "#validate", '#errors[data-pass="1"]')
    if int(page.locator("#errors").inner_text()) != size:
        raise AssertionError("Validation did not cover all fields")
    rebuilt = built() - start if inspect else 0
    invalid = page.locator('#managed-load input[aria-invalid="true"]')
    if inspect and invalid.count() != size:
        raise AssertionError("Missing invalid states")
    field = page.locator("#field-1")
    field.fill("Alterado")
    field.blur()
    edited = measure(page, "#validate", '#errors[data-pass="2"]')
    if int(page.locator("#errors").inner_text()) != size - 1:
        raise AssertionError("Edit did not clear exactly one validation error")
    if inspect and (invalid.count() != size - 1 or field.get_attribute("aria-invalid") == "true"):
        raise AssertionError("Invalid field state after editing")
    page.locator("#release").click()
    field.wait_for(state="detached")
    immediate, after, live, checks = released(page)
    return dict(size=size, rebuilt=rebuilt if inspect else None, before=before, mounted=mounted,
                immediate=immediate, after=after, live=live, checks=checks,
                renderMs=render, validateMs=validate, revalidateMs=edited)


def grid(page):
    before, _ = sample(page)
    actions = ".omni-grid-edit-actions button"
    render = measure(page, "#grid", actions)
    mounted, _ = sample(page)
    visible = page.locator(actions).count()
    if not 0 < visible < 100:
        raise AssertionError(f"Unexpected virtualized row count: {visible}")
    edit = measure(page, actions, "#grid-value")
    page.locator("#grid-value").fill("Update")
    page.locator("#grid-value").blur()
    measure(page, ".omni-grid-edit-actions:has(button + button) button", '#revision[data-saves="1"]')
    refresh = []
    for revision in range(1, 6):
        refresh.append(measure(page, "#refresh", f'#revision[data-version="{revision}"]'))
    page.locator("#complete").click()
    page.locator(actions + ":enabled").first.wait_for()
    result = page.locator("#revision")
    if result.inner_text() != "V5" or result.get_attribute("data-saves") != "1" or page.locator("#grid-value").count():
        raise AssertionError("Stale editor or duplicate save")
    page.locator("#release").click()
    page.locator("#revision").wait_for(state="detached")
    immediate, after, live, checks = released(page)
    return dict(size=100000, before=before, mounted=mounted, immediate=immediate, after=after, live=live, checks=checks, visible=visible,
                renderMs=render, editMs=edit, refreshMs=refresh)


def main(url):
    if urlparse(url).hostname not in {"localhost", "127.0.0.1"}:
        raise ValueError("Local benchmark only")
    with sync_playwright() as api:
        browser = api.chromium.launch()
        page = browser.new_page()
        page.on("pageerror", lambda error: print(error, file=sys.stderr))
        page.goto(url + "/__bench/managed")
        page.locator("#managed-load").wait_for(timeout=15000)
        for size in (50, 100, 500):
            for index in range(4):
                result = forms(page, size)
                print(json.dumps(dict(result, iteration=index)), flush=True)
        for index in range(4):
            print(json.dumps(dict(grid(page), iteration=index)), flush=True)
        browser.close()


if __name__ == "__main__":
    main(sys.argv[1])
