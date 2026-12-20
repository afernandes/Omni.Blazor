"""Exercise a real HttpClient provider against a disposable local SQLite database."""
import json
import sqlite3
import sys
from contextlib import closing, contextmanager
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from tempfile import TemporaryDirectory
from threading import Event, Thread
from urllib.parse import parse_qs, urlparse

from playwright.sync_api import expect, sync_playwright


@contextmanager
def database(origin):
    with TemporaryDirectory() as folder:
        path = Path(folder) / "grid.db"
        with closing(sqlite3.connect(path)) as db:
            db.executescript("""
                CREATE TABLE items (id INTEGER PRIMARY KEY, label TEXT NOT NULL);
                WITH RECURSIVE numbers(n) AS (
                    VALUES(1) UNION ALL SELECT n+1 FROM numbers WHERE n<1000000
                ) INSERT INTO items SELECT n, 'SQLite ' || n FROM numbers;
            """)
            total = db.execute("SELECT count(*) FROM items").fetchone()[0]
            assert total == 1_000_000

        class Rows(BaseHTTPRequestHandler):
            calls = []
            slow = Event()
            fail = Event()

            def log_message(self, *args):
                pass

            def do_GET(self):
                url = urlparse(self.path)
                try:
                    params = parse_qs(url.query)
                    skip, top = (int(params[name][0]) for name in ("skip", "top"))
                    if url.path != "/rows" or not (0 <= skip < total and 1 <= top <= 100):
                        raise ValueError()
                except (ValueError, KeyError):
                    self.send_error(400)
                    return
                self.calls.append((skip, top))
                if self.slow.is_set():
                    self.slow.clear()
                    self.server.started.set()
                    self.server.resume.wait(8)
                with closing(sqlite3.connect(path)) as db:
                    rows = db.execute("SELECT id, label FROM items WHERE id > ? ORDER BY id LIMIT ?",
                                      (skip, top)).fetchall()
                data = json.dumps(dict(rows=rows, total=total)).encode()
                self.send_response(503 if self.fail.is_set() else 200)
                self.send_header("Access-Control-Allow-Origin", origin)
                self.send_header("Cache-Control", "no-store")
                self.send_header("Content-Type", "application/json")
                self.send_header("Content-Length", str(len(data)))
                self.end_headers()
                try:
                    self.wfile.write(data)
                except ConnectionError:
                    pass

        with ThreadingHTTPServer(("127.0.0.1", 53979), Rows) as server:
            server.daemon_threads = False
            server.started, server.resume = Event(), Event()
            worker = Thread(target=server.serve_forever)
            worker.start()
            try:
                yield server, Rows
            finally:
                server.resume.set()
                server.shutdown()
                worker.join()


def scroll(grid, ratio):
    grid.evaluate("(el, ratio) => el.scrollTop = (el.scrollHeight - el.clientHeight) * ratio", ratio)


def row(grid, index):
    return grid.locator(f'tr[data-remote-index="{index}"]')


def verify(grid, index):
    target = row(grid, index)
    expect(target).to_be_in_viewport(timeout=10000)
    expect(target).to_contain_text(f"SQLite {index + 1}")


def wait_for_measurement(page):
    # Wait for the first measured row height to replace the 44px estimate.
    # A percentage jump against the provisional extent targets a different record.
    page.wait_for_function("""() => {
        const body = document.querySelector('#managed-load .omni-grid-scroller tbody');
        const rows = body?.querySelectorAll('tr[data-remote-index]');
        if (!rows?.length) return false;
        const height = rows[0].getBoundingClientRect().height;
        return Math.abs(parseFloat(body.firstElementChild.style.height) + parseFloat(body.lastElementChild.style.height) +
            rows.length * height - 8000000) < 20;
    }""", timeout=10000)


def keyboard(grid):
    tabstop = grid.locator("tr[tabindex='0']")
    expect(tabstop).to_have_count(1)
    expect(tabstop).to_be_in_viewport()
    if not tabstop.evaluate("""el => {
        const rect = el.getBoundingClientRect();
        return rect.top >= el.closest('table').querySelector('thead th').getBoundingClientRect().bottom - 1
            && rect.bottom <= el.closest('.omni-grid-scroller').getBoundingClientRect().bottom + 1;
    }"""):
        raise AssertionError("Tab stop clipped by header or viewport")
    tabstop.focus()
    for key, index in [("End", 999_999), ("ArrowUp", 999_998), ("Home", 0)] + [
            ("ArrowDown", i) for i in range(1, 40)]:
        tabstop.press(key)
        target = row(grid, index)
        try:
            expect(target).to_be_focused()
        except AssertionError:
            print(grid.evaluate("""el => [el.scrollTop, el.clientHeight,
                document.activeElement?.dataset.remoteIndex,
                [...el.querySelectorAll('tr[data-remote-index]')].map(r => r.dataset.remoteIndex)]"""),
                  file=sys.stderr)
            raise
        expect(target).to_have_attribute("aria-selected", "true")
        expect(target).to_have_attribute("aria-rowindex", str(index + 2))
        expect(tabstop).to_have_count(1)
        expect(target).to_be_in_viewport()
        if not target.evaluate("""el => {
            const head = el.closest('table').querySelector('thead th');
            return el.getBoundingClientRect().top >= head.getBoundingClientRect().bottom - 1;
        }"""):
            raise AssertionError(("Focused row hidden behind header", index))
    print(json.dumps(dict(keyboard=True, last=index)), flush=True)


def retention(page, grid, cycles):
    sample = page.locator("#sample-data")
    release = page.locator("#release")
    mount = page.locator("#http-grid")
    for cycle in range(1, cycles + 1):
        if cycle > 1:
            mount.evaluate("button => button.click()")
            grid.scroll_into_view_if_needed()
            verify(grid, 0)
            wait_for_measurement(page)
        scroll(grid, 0.5)
        verify(grid, 500_000)
        scroll(grid, 1)
        verify(grid, 999_999)
        release.evaluate("button => button.click()")
        expect(grid).to_have_count(0)
        if cycle == 1 or cycle % 10 == 0 or cycle == cycles:
            for _ in range(2):
                current = int(sample.get_attribute("data-round"))
                page.locator("#sample").evaluate("button => button.click()")
                expect(sample).to_have_attribute("data-round", str(current + 1))
            live = int(sample.get_attribute("data-live"))
            print(json.dumps(dict(cycle=cycle, live=live, managed=int(sample.inner_text()))), flush=True)
            if live > 1:
                raise AssertionError("Multiple grids still reachable after collection")


def run(url, cycles, engine):
    if urlparse(url).hostname != "127.0.0.1":
        raise ValueError("Use local host only")
    with database(url) as (server, api), sync_playwright() as playwright:
        browser = getattr(playwright, engine).launch()
        page = browser.new_page()
        errors = []
        page.on("pageerror", lambda error: errors.append(str(error)))
        page.goto(url + "/__bench/managed")
        page.locator("#http-grid").click()
        grid = page.locator("#managed-load .omni-grid-scroller")
        grid.scroll_into_view_if_needed()
        verify(grid, 0)
        wait_for_measurement(page)
        scroll(grid, 0.5)
        verify(grid, 500_000)
        scroll(grid, 1)
        verify(grid, 999_999)
        print(json.dumps(dict(requests=api.calls.copy())), flush=True)
        api.slow.set()
        scroll(grid, 0.25)
        if not server.started.wait(5):
            raise AssertionError("Missing slow request")
        try:
            scroll(grid, 0.75)
            verify(grid, 750_000)
        finally:
            server.resume.set()
        alert = page.locator("#managed-load [role=alert]")
        scroll(grid, 0)
        verify(grid, 0)
        api.fail.set()
        scroll(grid, 1)
        expect(alert).to_be_visible()
        scroll(grid, 0)
        verify(grid, 0)
        expect(alert).to_have_count(0)
        before = len(api.calls)
        scroll(grid, 0.5)
        expect(alert).to_be_visible()
        alert.evaluate("""el => new Promise(resolve => {
            let remaining = 8;
            const frame = () => --remaining ? requestAnimationFrame(frame) : resolve();
            requestAnimationFrame(frame);
        })""")
        if len(api.calls) != before + 1:
            raise AssertionError(("Resize resubmitted a failed request", api.calls[before:]))
        api.fail.clear()
        alert.locator("button").click(timeout=5000)
        verify(grid, 500_000)
        expect(alert).to_have_count(0)
        print(json.dumps(dict(recovered=True, calls=len(api.calls))), flush=True)
        keyboard(grid)
        retention(page, grid, cycles)
        if errors:
            raise AssertionError(errors)
        browser.close()


if __name__ == "__main__":
    run(sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 0, sys.argv[3] if len(sys.argv) > 3 else 'chromium')
