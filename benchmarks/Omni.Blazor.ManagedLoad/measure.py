"""Measure rendered Omni controls on the opt-in local benchmark route."""
import json
import sys
from urllib.parse import urlparse

from playwright.sync_api import sync_playwright


def measure(page, selector, condition):
    return page.evaluate("""([selector, condition]) => new Promise((resolve, reject) => {
        const root = document.getElementById('managed-load');
        const observer = new MutationObserver(check);
        const timeout = setTimeout(() => {
            observer.disconnect();
            reject(new Error(condition + ' was not rendered'));
        }, 15000);
        function check() {
            if (!document.querySelector(condition)) return;
            observer.disconnect();
            clearTimeout(timeout);
            resolve(performance.now() - start);
        }
        observer.observe(root, {attributes:true, subtree:true, characterData:true, childList:true});
        const start = performance.now();
        document.querySelector(selector).click();
        check();
    })""", [selector, condition])


def sample(page):
    result = page.locator("#sample-data")
    revision = int(result.get_attribute("data-round")) + 1
    measure(page, "#sample", f'#sample-data[data-round="{revision}"]')
    return int(result.inner_text()), int(result.get_attribute("data-live"))


def forms(page, size):
    before, _ = sample(page)
    render = measure(page, f"#size-{size}", f"#field-{size}")
    assert page.locator("#managed-load input[id^=field-]").count() == size
    mounted, _ = sample(page)
    validate = measure(page, "#validate", '#errors[data-pass="1"]')
    assert int(page.locator("#errors").inner_text()) == size
    field = page.locator("#field-1")
    field.fill("Alterado")
    field.blur()
    edited = measure(page, "#validate", '#errors[data-pass="2"]')
    assert int(page.locator("#errors").inner_text()) == size - 1
    page.locator("#release").click()
    field.wait_for(state="detached")
    after, live = sample(page)
    return dict(size=size, before=before, mounted=mounted, after=after, live=live,
                renderMs=render, validateMs=validate, revalidateMs=edited)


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
        browser.close()


if __name__ == "__main__":
    main(sys.argv[1])
