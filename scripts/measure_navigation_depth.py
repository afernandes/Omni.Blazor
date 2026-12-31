"""Compare prepared NV12 and NV18 WASM sites without changing either build."""
import argparse
import json
import statistics
from pathlib import Path

from playwright.sync_api import sync_playwright

from measure_navigation import open_page, serve, tabs
from overlay_retention import checkpoint, listener_inventory, summarize


ROUTES = {
    "tree-grid": "[data-testid=virtual-tree] [data-tree-window]",
    "popover": "[data-testid=report-menu] [popovertarget]",
    "context-menu": "[data-testid=transfer-branch]",
    "tabs": ".omni-tab-list",
    "breadcrumb": ".omni-breadcrumb-overflow",
}


def audit(page):
    return page.evaluate("""async () => {
        const result = await axe.run(document, {resultTypes:['violations','incomplete']});
        return {version: result.testEngine.version,
            violations: result.violations.map(r => ({id:r.id, count:r.nodes.length})),
            review:result.incomplete.map(r => r.id)};
    }""")


def inspect_open(page, route):
    if route == "popover":
        menu = page.get_by_test_id("report-menu")
        menu.locator("[popovertarget]").first.click()
        menu.locator(".omni-menu-branch:popover-open button:focus").first.wait_for()
    elif route == "context-menu":
        page.get_by_test_id("transfer-branch").click()
        page.get_by_role("menuitem", name="Filiais").click()
        page.get_by_role("menuitem", name="Filial 01").wait_for()
    elif route == "tabs":
        page.locator(".omni-tab-list button").first.click()
        page.locator(".omni-tab-list [role=menu]").wait_for()
    elif route == "breadcrumb":
        page.get_by_test_id("compact-trail").evaluate("el => el.style.width = '280px'")
        page.locator(".omni-breadcrumb-overflow button").click()
        page.locator(".omni-breadcrumb-overflow [role=menu]").wait_for()
    return audit(page)


def inventory(browser, url, axe):
    routes = {}
    for route, selector in ROUTES.items():
        page = open_page(browser, url, route)
        try:
            page.evaluate("document.fonts.ready.then(() => true)")
            page.add_script_tag(path=str(axe))
            count = page.locator(selector).count()
            routes[route] = {"markers": count, "axe": audit(page)}
            if count and route != "tree-grid":
                routes[route]["open"] = inspect_open(page, route)
        finally:
            page.close()
    return routes


def tree_edges(browser, url):
    page = open_page(browser, url, "tree-grid")
    try:
        grid = page.get_by_test_id("virtual-tree")
        grid.locator("tr[aria-rowindex='2']").focus()
        samples = []
        for cycle in range(-2, 20):
            start = page.evaluate("performance.now()")
            for key, row in (("End", 5001), ("ArrowLeft", 4992), ("Home", 2)):
                page.keyboard.press(key)
                grid.locator(f"tr[aria-rowindex='{row}']:focus").wait_for()
            if cycle >= 0:
                samples.append(round(page.evaluate("performance.now()") - start, 2))
        return {"round_trip_ms": samples, "median_ms": statistics.median(samples),
                "visible_window": grid.locator("tr[aria-rowindex]").count()}
    finally:
        page.close()


def paired_tree(browser, origins, pairs):
    results = []
    for index in range(pairs):
        order = list(origins)[::1 if index % 2 == 0 else -1]
        results.append({name: tree_edges(browser, origins[name]) for name in order})
    return results


def tab_list(browser, url, cycles):
    page = open_page(browser, url, "tabs")
    queue = page.get_by_test_id("tab-queue")
    button = queue.locator(".omni-tab-list button").first
    menu = queue.get_by_role("menu")
    session = page.context.new_cdp_session(page)
    refs = page.evaluate_handle("[]")
    samples = []
    try:
        for cycle in range(-3, cycles + 1):
            button.click()
            menu.locator("[role=menuitem]:focus").wait_for()
            if cycle > 0:
                menu.evaluate("(node, refs) => refs.push(new WeakRef(node))", refs)
            page.keyboard.press("Escape")
            menu.wait_for(state="detached")
            if cycle in (0, cycles // 2, cycles):
                samples.append(checkpoint(page, session, refs, cycle))
        return summarize(samples, cycles)
    finally:
        refs.dispose()
        session.detach()
        page.close()


def menu_levels(browser, url, cycles):
    page = open_page(browser, url, "popover")
    menu = page.get_by_test_id("report-menu")
    session = page.context.new_cdp_session(page)
    samples = []
    try:
        trigger = menu.locator("[popovertarget]").first
        trigger.focus()
        for cycle in range(-3, cycles + 1):
            for depth in (1, 2):
                page.keyboard.press("ArrowRight")
                menu.locator(".omni-menu-branch:popover-open " * depth + "button:focus").wait_for()
            for _ in range(2):
                page.keyboard.press("ArrowLeft")
            menu.locator(":scope > button:focus").wait_for()
            if cycle in (0, cycles // 2, cycles):
                page.evaluate("() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))")
                samples.append({"cycle": cycle, "listeners": listener_inventory(session),
                                "open": menu.locator(":popover-open").count()})
        return samples
    finally:
        session.detach()
        page.close()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("baseline", type=Path)
    parser.add_argument("current", type=Path)
    parser.add_argument("axe", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cycles", type=int, default=200)
    parser.add_argument("--tree-pairs", type=int, choices=range(1, 21))
    args = parser.parse_args()
    if not 10 <= args.cycles <= 5000:
        parser.error("Choose 10 to 5000 cycles")
    with sync_playwright() as pw, serve(args.baseline) as base, serve(args.current) as current:
        browser = pw.chromium.launch()
        origins = {"NV12": base, "NV18": current}
        if args.tree_pairs:
            data = {"chromium": browser.version, "pairs": paired_tree(browser, origins, args.tree_pairs)}
            args.output.write_bytes((json.dumps(data, indent=2) + "\n").encode())
            browser.close()
            return
        data = {"chromium": browser.version, "cycles": args.cycles, "tabs": tabs(browser, origins)}
        for name, url in origins.items():
            data[name] = {"routes": inventory(browser, url, args.axe.resolve(strict=True)),
                          "tree": tree_edges(browser, url)}
        data["branches"] = menu_levels(browser, current, args.cycles)
        data["list"] = tab_list(browser, current, args.cycles)
        browser.close()
    args.output.write_bytes((json.dumps(data, indent=2) + "\n").encode())
    for route, result in data["NV18"]["routes"].items():
        if not result["markers"] or result["axe"]["violations"] or result.get("open", {}).get("violations"):
            raise SystemExit(f"Check controls or new accessibility findings in {route}")
    if data["list"]["growing"] or any(row["alive"] for row in data["list"]["samples"]):
        raise SystemExit("Check tab list retention")
    if any(s["open"] or s["listeners"] != data["branches"][0]["listeners"] for s in data["branches"]):
        raise SystemExit("Check menu dismissal and listener cleanup")


if __name__ == "__main__":
    main()
