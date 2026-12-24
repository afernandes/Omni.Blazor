"""Two independent browser contexts, one isolated Server process and a real circuit reconnect."""
import os

from playwright.sync_api import sync_playwright

from operations import serve


def check(page, **state):
    selector = "output" + "".join(f"[data-{key}='{value}']" for key, value in state.items())
    page.wait_for_selector(selector, state="attached", timeout=8000)


def stage(page, quantity):
    page.fill("#qty", str(quantity))
    page.click("#stage")
    check(page, pending=1)


def interrupt(page):
    page.evaluate("""() => {
        window.oldSocket = window.gridSocket;
        if (oldSocket.readyState !== WebSocket.OPEN) throw Error('Circuit not connected');
        oldSocket.close(4001, 'Test disconnect');
    }""")
    page.wait_for_function("""() => oldSocket !== gridSocket &&
        gridSocket.readyState === WebSocket.OPEN &&
        document.querySelector('#components-reconnect-modal')?.style.display === 'none'""", timeout=20000)


def exercise(browser, url):
    errors = []
    pages = [browser.new_page(), browser.new_page()]
    for page in pages:
        page.on("pageerror", lambda error: errors.append(str(error)))
        page.add_init_script("""window.WebSocket = class extends WebSocket {
            constructor(...args) {
                super(...args);
                if (new URL(this.url).pathname.endsWith('/_blazor')) window.gridSocket = this;
            }
        }""")
        page.goto(url + "/sessions")
        check(page, quantity=10, version=0)
    a, b = pages
    stage(a, 42)
    stage(b, 43)
    a.click("#commit")
    check(a, version=1, quantity=42, pending=0)
    b.click("#commit")
    b.wait_for_selector(".omni-grid-cell-error")
    check(b, pending=1, calls=1)
    b.click("#resolve")
    b.click("#commit")
    check(b, version=2, quantity=43, calls=2, pending=0)
    a.click("#refresh")
    check(a, version=2, quantity=43)
    print("Conflict resolved at revision 2", flush=True)
    stage(a, 44)
    interrupt(a)
    check(a, calls=1, pending=1)
    a.click("#unknown")
    check(a, unknown=1, calls=2, pending=1)
    b.click("#refresh")
    check(b, version=3, quantity=44)
    interrupt(a)
    a.click("#commit")
    a.click("#confirm")
    check(a, pending=0, unknown=0, version=3, quantity=44, calls=2)
    b.click("#refresh")
    check(b, version=3, quantity=44)
    assert not errors, errors
    print("Two reconnections, one acknowledged revision after uncertain write", flush=True)
    for page in pages:
        page.context.close()


if __name__ == "__main__":
    with serve("server") as origin, sync_playwright() as pw:
        browser = pw.chromium.launch(channel=os.getenv("GRID_BROWSER_CHANNEL"))
        try:
            exercise(browser, origin)
        finally:
            browser.close()
