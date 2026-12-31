"""Measure focus in the page and compare tab menu lifetime with and without test references."""
import argparse
import json
import statistics
from pathlib import Path

from playwright.sync_api import sync_playwright

from measure_navigation import open_page, serve
from overlay_retention import checkpoint
from measure_navigation_depth import inventory


TREE = """async grid => {
    const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
    const samples = [];
    const steps = [['End', 5001], ['ArrowLeft', 4992], ['Home', 2]];
    grid.querySelector('tr[aria-rowindex="2"]').focus();
    for (let round = -5; round < 50; round++) {
        let duration = 0;
        for (const [key, index] of steps) {
            await frame();
            const target = document.activeElement;
            const elapsed = await new Promise((resolve, reject) => {
                const timer = setTimeout(() => reject(new Error('Focus timeout: ' + key)), 3000);
                grid.addEventListener('focusin', e => {
                    clearTimeout(timer);
                    if (Number(e.target.getAttribute('aria-rowindex')) !== index)
                        reject(new Error('Unexpected row: ' + e.target.outerHTML.slice(0, 100)));
                    resolve(performance.now() - start);
                }, {once:true});
                const start = performance.now();
                target.dispatchEvent(new KeyboardEvent('keydown', {key, bubbles:true, cancelable:true}));
            });
            duration += elapsed;
        }
        if (round >= 0) samples.push(+duration.toFixed(2));
    }
    return samples;
}"""

SCROLL = """async () => {
    const url = performance.getEntriesByType('resource').find(r => r.name.includes('/omni-data.')).name;
    const mod = await import(url);
    const root = document.createElement('div');
    const view = document.createElement('div');
    view.className = 'omni-tree-grid-scroller';
    view.dataset.rowHeight = '48';
    view.dataset.treeWindow = '1';
    root.append(view);
    const calls = [];
    const handle = mod.invoke('mountTreeGridKeys', [root, {
        invokeMethodAsync: (...args) => calls.push(args)
    }]);
    const tick = () => new Promise(resolve => requestAnimationFrame(resolve));
    try {
        for (let i = 0; i < 20; i++) {
            view.dispatchEvent(new Event('scroll'));
            await tick();
        }
        const repeated = calls.length;
        view.dispatchEvent(new Event('scroll'));
        view.dataset.treeWindow = '2';
        view.dispatchEvent(new Event('scroll'));
        await tick();
        return {repeated, latest: calls.slice(repeated)};
    } finally {
        handle.dispose();
    }
}"""

TAB_CYCLE = """async ([count, refs]) => {
    const queue = document.querySelector('[data-testid=tab-queue]');
    const button = queue.querySelector('.omni-tab-list button');
    const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
    for (let i = 0; i < count; i++) {
        button.click();
        let menu;
        for (let attempt = 0; attempt < 60; attempt++) {
            await frame();
            menu = queue.querySelector('[role=menu]');
            if (menu?.contains(document.activeElement)) break;
        }
        if (!menu?.contains(document.activeElement)) throw new Error('Missing menu focus');
        if (refs) refs.push(new WeakRef(menu));
        document.activeElement.dispatchEvent(new KeyboardEvent('keydown', {
            key:'Escape', bubbles:true, cancelable:true
        }));
        for (let attempt = 0; menu.isConnected && attempt < 60; attempt++) await frame();
        if (menu.isConnected) throw new Error('Menu did not close');
    }
}"""


def lifetime(browser, url, cycles, track):
    page = open_page(browser, url, 'tabs')
    session = page.context.new_cdp_session(page)
    refs = page.evaluate_handle('[]')
    samples = []
    try:
        page.evaluate(TAB_CYCLE, [20, None])
        for step in range(5):
            if step:
                page.evaluate(TAB_CYCLE, [cycles // 4, refs if track else None])
            sample = checkpoint(page, session, refs, step * cycles // 4)
            if sample["alive"] or sample["tracked"] != (sample["cycle"] if track else 0):
                raise RuntimeError("Unexpected menu retention or count")
            samples.append(sample)
        if samples[-1]["listeners"] != samples[0]["listeners"]:
            raise RuntimeError("Window or document listeners changed after closing tab menus")
        return samples
    finally:
        refs.dispose()
        session.detach()
        page.close()


def compare(browser, baseline, current, axe):
    results = {"chromium": browser.version, "pairs": []}
    with serve(baseline) as previous:
        sites = {"NV18": previous, "NV24": current}
        for index in range(6):
            pair = {}
            for revision in list(sites)[::1 if index % 2 == 0 else -1]:
                page = open_page(browser, sites[revision], "tree-grid")
                try:
                    pair[revision] = page.get_by_test_id("virtual-tree").evaluate(TREE)
                finally:
                    page.close()
            results["pairs"].append(pair)
        for revision, url in sites.items():
            results[revision] = {"routes": inventory(browser, url, axe), "layout": layout(browser, url)}
    return results


def layout(browser, url):
    results = {}
    for name, test_id, selector in [
        ("breadcrumb", "compact-trail", "a"),
        ("popover", "report-menu", ".omni-menu-item-label"),
        ("tabs", "tab-queue", ".omni-tab > span:last-child"),
    ]:
        page = open_page(browser, url, name)
        try:
            root = page.get_by_test_id(test_id)
            results[name] = root.evaluate("""(el, selector) => {
                el.dir = 'rtl';
                el.style.cssText = 'width:280px!important;max-width:280px!important;zoom:2!important';
                const label = el.querySelector(selector);
                label.textContent = 'A'.repeat(70);
                return {scroll:el.scrollWidth, width:el.clientWidth, label:label.getBoundingClientRect().width};
            }""", selector)
            if name == "popover":
                root.locator("[popovertarget]").first.click()
                root.locator(".omni-menu-branch:popover-open button:focus").first.wait_for()
                results[name]["typeahead"] = page.evaluate("""() => {
                    for (const key of ['d', 'o', 'p', 'l'])
                        document.activeElement.dispatchEvent(new KeyboardEvent('keydown',
                            {key, bubbles:true, cancelable:true}));
                    return document.activeElement.textContent.trim();
                }""")
        finally:
            page.close()
    return results


def heap_summary(session):
    chunks = []

    def collect(event):
        chunks.append(event["chunk"])

    session.on("HeapProfiler.addHeapSnapshotChunk", collect)
    try:
        session.send("HeapProfiler.takeHeapSnapshot", {"reportProgress": False})
    finally:
        session.remove_listener("HeapProfiler.addHeapSnapshotChunk", collect)
    snapshot = json.loads("".join(chunks))
    meta = snapshot["snapshot"]["meta"]
    nodes = snapshot["nodes"]
    fields = meta["node_fields"]
    types = meta["node_types"][fields.index("type")]
    groups = {}
    for offset in range(0, len(nodes), len(fields)):
        kind = types[nodes[offset + fields.index("type")]]
        name = snapshot["strings"][nodes[offset + fields.index("name")]]
        key = kind if kind != "object" else f"{kind}:{name}"
        group = groups.setdefault(key, [0, 0])
        group[0] += 1
        group[1] += nodes[offset + fields.index("self_size")]
    return groups


def investigate(browser, url, cycles):
    page = open_page(browser, url, "tabs")
    session = page.context.new_cdp_session(page)
    samples = []
    try:
        # Only in the isolated diagnostic page. Keep counts, never module references.
        counter = page.evaluate_handle("""() => {
            const counts = {runtime: 0, other: 0};
            WebAssembly.Module = new Proxy(WebAssembly.Module, {
                construct(target, args, ctor) {
                    const instance = Reflect.construct(target, args, ctor);
                    if (new Error().stack.includes('/dotnet.runtime.')) counts.runtime++;
                    else counts.other++;
                    return instance;
                }
            });
            return counts;
        }""")
        compiled = []
        session.send("HeapProfiler.enable")
        page.evaluate(TAB_CYCLE, [20, None])
        for step in range(3):
            if step:
                page.evaluate(TAB_CYCLE, [cycles // 2, None])
            session.send("HeapProfiler.collectGarbage")
            samples.append(heap_summary(session))
            compiled.append(counter.json_value())
        keys = set().union(*samples)
        rows = {key: [sample.get(key, [0, 0]) for sample in samples] for key in keys}
        changes = {key: rows[key] for key in sorted(rows)
                if abs(rows[key][-1][1] - rows[key][0][1]) >= 4096
                or abs(rows[key][-1][0] - rows[key][0][0]) >= 100}
        counter.dispose()
        return {"constructed": compiled, "groups": changes}
    finally:
        session.detach()
        page.close()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cycles", type=int, default=1000)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--heap", action="store_true")
    mode.add_argument("--compare", type=Path, nargs=2, metavar=("BASELINE", "AXE"))
    args = parser.parse_args()
    if args.cycles < 4 or args.cycles % 4:
        parser.error("Use a positive multiple of four")
    with sync_playwright() as pw, serve(args.site) as url:
        browser = pw.chromium.launch()
        if args.compare:
            baseline, axe = args.compare
            result = compare(browser, baseline, url, axe.resolve(strict=True))
            args.output.write_bytes((json.dumps(result, indent=2) + "\n").encode())
            browser.close()
            for route in result["NV24"]["routes"].values():
                if not route["markers"] or route["axe"]["violations"] or route.get("open", {}).get("violations"):
                    raise SystemExit("Inspect NV24 accessibility results")
            return
        if args.heap:
            profile = {"cycles": args.cycles, **investigate(browser, url, args.cycles)}
            args.output.write_bytes((json.dumps(profile, indent=2) + "\n").encode())
            browser.close()
            return
        page = open_page(browser, url, "tree-grid")
        grid = page.get_by_test_id("virtual-tree")
        samples = grid.evaluate(TREE)
        scroll = page.evaluate(SCROLL)
        page.close()
        result = {"chromium": browser.version, "focus_ms": samples,
                  "median_ms": statistics.median(samples), "scroll": scroll,
                  "untracked": lifetime(browser, url, args.cycles, False),
                  "tracked": lifetime(browser, url, args.cycles, True)}
        browser.close()
    args.output.write_bytes((json.dumps(result, indent=2) + "\n").encode())


if __name__ == "__main__":
    main()
