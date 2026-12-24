"""Release builds of GridBrowser and GridWasm. Use GRID_OUTPUT for JSON and screenshots."""
from contextlib import contextmanager
import json
import os
from pathlib import Path
import socket
import statistics
import subprocess
import time
import urllib.request

from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parent
OUT = Path(os.environ.get("GRID_OUTPUT", "artifacts/grid-operations"))


@contextmanager
def serve(mode):
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{sock.getsockname()[1]}"
    cwd = ROOT
    args = ["dotnet", "bin/Release/net10.0/GridBrowser.dll"]
    if mode == "wasm":
        cwd = ROOT.parent / "GridWasm"
        cache = Path(os.getenv("NUGET_PACKAGES") or Path.home() / ".nuget/packages")
        tool = cache / "microsoft.aspnetcore.components.webassembly.devserver/10.0.16/tools/blazor-devserver.dll"
        args = ["dotnet", str(tool), "--applicationpath", str(cwd / "bin/Release/net10.0/GridWasm.dll")]
    host = subprocess.Popen(args + ["--urls", url], cwd=cwd, stdout=subprocess.DEVNULL,
                            env={**os.environ, "ASPNETCORE_ENVIRONMENT": "Development"})
    try:
        for _ in range(150):
            try:
                with urllib.request.urlopen(url, timeout=2):
                    break
            except OSError:
                if host.poll() is not None:
                    raise
                time.sleep(0.2)
        else:
            raise TimeoutError(mode)
        yield url
    finally:
        host.terminate()
        host.wait(timeout=10)


MEASURE = """action => new Promise((resolve,reject) => {
    const root = document.querySelector('article');
    const selector = action === 'edit' ? 'article tbody .omni-grid-edit-actions button, article tbody button.edit' : '#' + action;
    const start = performance.now();
    const timeout = setTimeout(() => reject(action + ' timeout: ' + root.innerText.slice(0,150)), 8000);
    function next() {
        const rows = root.querySelectorAll('tbody tr');
        const text = rows[0]?.cells[0]?.textContent.trim();
        const done = action === 'group' ? root.querySelectorAll('.omni-grid-group-row,.rz-group-row').length === 2 :
            action === 'edit' ? root.querySelector('tbody input')?.value === '100' :
            action === 'sort' ? text === '1' && rows.length === 100 :
            rows.length === 50 && rows[49].cells[0].textContent.trim() === '51';
        if (!done) return requestAnimationFrame(next);
        const visible = performance.now() - start;
        requestAnimationFrame(() => requestAnimationFrame(() => {
            clearTimeout(timeout);
            resolve([performance.now() - start, visible]);
        }));
    }
    document.querySelector(selector).click();
    requestAnimationFrame(next);
})"""


def run(browser, url, label):
    page = browser.new_page(viewport={"width": 1280, "height": 800})
    errors = []
    page.on("pageerror", lambda e: errors.append(str(e)))
    page.on("console", lambda m: print(label, m.text[:400], flush=True) if m.type == "error" else None)
    page.on("response", lambda r: errors.append(f"{r.status} {r.url}") if r.status >= 400 else None)
    page.add_init_script("""document.addEventListener("DOMContentLoaded", () => {
        const link = document.createElement("link");
        link.rel = "icon";
        link.href = "data:,";
        document.head.append(link);
    });""")
    page.goto(url)
    page.wait_for_selector("output[data-cycle]")
    page.click("#operations")
    results = {}
    if os.getenv("GRID_RESTORE"):
        page.click("#restore")
    order = ["omni", "radzen"]
    if os.getenv("GRID_FIRST") == "radzen":
        order.reverse()
    for grid in order:
        if page.locator("article").get_attribute("data-grid") != grid:
            page.click("#switch")
        page.wait_for_selector(f"article[data-grid={grid}]")
        for action in ("sort", "filter", "group", "edit"):
            samples = []
            profiles = []
            for _ in range(int(os.getenv("GRID_SAMPLES", "7")) + 1):
                version = page.locator("article").get_attribute("data-version")
                page.locator("#reset").evaluate("b => b.click()")
                page.wait_for_function("""v => {
                    const root = document.querySelector("article");
                    return root.dataset.version !== v && root.querySelectorAll("tbody tr").length === 100 &&
                        root.querySelector("tbody td").textContent.trim() === "100";
                }""", arg=version, timeout=8000)
                samples.append(page.evaluate(MEASURE, action))
                if grid == "omni" and action != "edit":
                    page.locator("#read-profile").click()
                    current = page.locator("article").get_attribute("data-version")
                    published = page.locator(f"#profile[data-version='{current}']")
                    profile = published.evaluate("e => ({...e.dataset})")
                    profiles.append({k: float(v.replace(",", ".")) for k, v in profile.items()})
            if profiles:
                expected = 50 if action == "filter" else 100
                if any(p["rows"] != expected for p in profiles):
                    raise AssertionError((action, profiles))
                for key in ("prepare", "first", "span", "capture", "rows"):
                    results[f"{grid}-{action}-{key}"] = round(statistics.median(x[key] for x in profiles[1:]), 3)
            results[f"{grid}-{action}"] = round(statistics.median(x[0] for x in samples[1:]), 2)
            results[f"{grid}-{action}-dom"] = round(statistics.median(x[1] for x in samples[1:]), 2)
            if grid == "omni" and action == "edit":
                for width in (1280, 390):
                    page.set_viewport_size({"width": width, "height": 800})
                    page.screenshot(path=OUT / f"{label}-{width}.png")
                # On a phone the action column can be outside the initial viewport.
                # Keyboard navigation must reveal both controls inside the scroller.
                editor = page.locator("article tbody input").first
                editor.focus()
                for index in (0, 1):
                    page.keyboard.press("Tab")
                    button = page.locator("article tbody .omni-grid-edit-actions button").nth(index)
                    page.wait_for_function("""button => {
                        const host = button.closest('.omni-grid-scroller').getBoundingClientRect();
                        const box = button.getBoundingClientRect();
                        return document.activeElement === button && box.left >= host.left &&
                            box.right <= host.right + 1 && box.right <= innerWidth;
                    }""", arg=button.element_handle(), timeout=3000)
                page.keyboard.press("Enter")
                editor.wait_for(state="detached", timeout=3000)
                page.set_viewport_size({"width": 1280, "height": 800})
    assert not errors, errors
    print(label, results, flush=True)
    (OUT / f"{label}.json").write_text(json.dumps(results, indent=2))
    page.close()


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    with sync_playwright() as pw:
        for mode in os.getenv("GRID_MODES", "server wasm").split():
            with serve(mode) as url:
                for engine in os.getenv("GRID_ENGINES", "chromium firefox webkit").split():
                    options = {"executable_path": os.getenv("GRID_" + engine.upper())}
                    if engine == "chromium":
                        options["channel"] = os.getenv("GRID_BROWSER_CHANNEL")
                    browser = getattr(pw, engine).launch(**options)
                    try:
                        run(browser, url, mode + "-" + engine)
                    finally:
                        browser.close()
