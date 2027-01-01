"""Probe delayed keyboard startup, input identity, IME and editor behavior in published WASM."""
import argparse
import json
from pathlib import Path

from playwright.sync_api import sync_playwright
from measure_navigation import open_page, serve
from measure_navigation_depth import audit


def keyboard(browser, url):
    page = browser.new_page()
    try:
        requests = []
        page.route("**/omni-virtual-keyboard*.js*", requests.append)
        session = page.context.new_cdp_session(page)
        page.goto(url + "/virtual-keyboard", wait_until="domcontentloaded")
        scope = page.locator('.omni-vkb-scope').last
        field = scope.locator('input')
        field.wait_for()
        session.send("Emulation.setCPUThrottlingRate", {"rate": 4})
        key = scope.locator('.omni-vkb-row').nth(5).locator("button").first
        key.wait_for()
        for _ in range(100):
            if requests:
                break
            page.wait_for_timeout(20)
        if not requests:
            raise RuntimeError("No delayed module")
        field.focus()
        blocked = key.evaluate("el => !!el.closest('[inert]')")
        if not blocked:
            key.click()
        for route in requests:
            route.continue_()
        page.wait_for_function("performance.getEntriesByType('resource').some(r => r.name.includes('/omni-virtual-keyboard.'))")
        field.focus()
        if blocked:
            key.click()
        page.get_by_role("combobox", name="Layout", exact=True).click()
        page.get_by_role("option", name="Azerty", exact=True).click()
        scope.locator('.omni-vkb-row').nth(5).wait_for(state="detached")
        field.focus()
        scope.locator('.omni-vkb-row').nth(1).locator("button").first.click()
        return {"blocked_until_ready": blocked, "value": field.input_value()}
    finally:
        page.close()


def textbox(browser, url):
    page = open_page(browser, url, "textbox")
    try:
        field = page.locator("#text-v7")
        field.fill("")
        page.evaluate("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))")
        field.focus()
        handle = field.element_handle()
        page.keyboard.type("abcd", delay=40)
        return {"same_node": handle.evaluate("el => el.isConnected"),
                "focus": field.evaluate("el => el === document.activeElement"), "value": field.input_value()}
    finally:
        page.close()


def mask(browser, url):
    page = open_page(browser, url, "masked")
    try:
        field = page.get_by_placeholder("ABC-1234", exact=True).first
        field.focus()
        page.wait_for_function("document.activeElement.dataset.omniMaskReady === 'true'")
        field.evaluate("""el => {
            el.dispatchEvent(new CompositionEvent('compositionstart', {bubbles:true}));
            el.value = 'C\\u0327A\\u0301𐐀1234';
            el.dispatchEvent(new InputEvent('input', {isComposing:true, bubbles:true}));
            el.dispatchEvent(new CompositionEvent('compositionend', {bubbles:true}));
        }""")
        page.evaluate("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))")
        return field.input_value()
    finally:
        page.close()


def editor(browser, url):
    page = open_page(browser, url, "html-editor")
    try:
        field = page.locator(".omni-he-content[contenteditable=true][aria-busy=false]").first
        return field.evaluate("""async el => {
            const url = performance.getEntriesByType('resource').find(r => r.name.includes('/omni-data.')).name;
            const {invoke} = await import(url);
            const call = (method, ...args) => invoke('htmlEditor' + method, [el, ...args]);
            call('SetHtml', 'original');
            el.focus();
            const selection = getSelection();
            const range = document.createRange();
            range.selectNodeContents(el);
            selection.removeAllRanges();
            selection.addRange(range);
            call('SaveSelection');
            range.collapse(true);
            call('RestoreSelection');
            const restored = selection.toString();
            call('SaveSelection');
            call('SetHtml', 'new');
            const target = document.createElement('input');
            document.body.append(target);
            target.focus();
            call('RestoreSelection');
            const focusPreserved = document.activeElement === target;
            target.remove();
            return {restored, focusPreserved};
        }""")
    finally:
        page.close()


def audit_fields(browser, url, axe):
    results = {}
    for route in ("virtual-keyboard", "textbox", "masked", "html-editor"):
        page = open_page(browser, url, route)
        try:
            page.add_script_tag(path=str(axe))
            page.evaluate("document.fonts.ready.then(() => true)")
            results[route] = audit(page)
        finally:
            page.close()
    return results


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("axe", type=Path)
    args = parser.parse_args()
    with sync_playwright() as pw, serve(args.site) as url:
        browser = pw.chromium.launch()
        result = {"chromium": browser.version,
                  "keyboard": keyboard(browser, url), "textbox": textbox(browser, url),
                  "mask": mask(browser, url), "editor": editor(browser, url),
                  "axe": audit_fields(browser, url, args.axe.resolve(strict=True))}
        browser.close()
    args.output.write_bytes((json.dumps(result, indent=2) + "\n").encode())


if __name__ == "__main__":
    main()
