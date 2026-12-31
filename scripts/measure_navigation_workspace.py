"""Compare NV06 and NV12 on prepared WASM sites, including opt-in controls."""
import argparse
import json
import statistics
from pathlib import Path

from playwright.sync_api import sync_playwright

from audit_component_states import scan
from measure_navigation import branches, open_page, serve, tab_retention, tabs


CONTROLS = {
    "tabs": {
        "close": ".omni-tab-close",
        "draggable": ".omni-tab[draggable=true]",
        "delete_shortcut": ".omni-tab[aria-keyshortcuts*=Delete]",
    },
    "panel-menu": {"filter": "#menu-filter", "active_path": "[data-testid=operations] [aria-current=page]"},
    "wireframes/drawer-variants": {"resize": ".omni-drawer-grip[role=separator]"},
    "stepper": {"optional_skip": "[data-testid=step-skip] .omni-stepper-foot button:has-text('Pular conferência')"},
}


def inspect(browser, url, axe):
    observations = {}
    for route, controls in CONTROLS.items():
        page = open_page(browser, url, route)
        try:
            page.evaluate("document.fonts.ready.then(() => true)")
            counts = {key: page.locator(selector).count() for key, selector in controls.items()}
            page.add_script_tag(path=str(axe))
            audit = page.evaluate("""async () => {
                const report = await axe.run(document, {resultTypes: ['violations', 'incomplete']});
                return {version: report.testEngine.version,
                        violations: report.violations.map(r => ({rule:r.id, count:r.nodes.length,
                            targets:r.nodes.slice(0,3).map(n => n.target)})),
                        review: report.incomplete.map(r => r.id)};
            }""")
            observations[route] = {"controls": counts, "axe": audit}
            if route == "stepper":
                page.add_init_script("""document.addEventListener('focusin', e => {
                    if (e.target.tagName === 'H1') window.__auditReady = true;
                }, true)""")
                session = page.context.new_cdp_session(page)
                try:
                    session.send("DOM.enable")
                    session.send("CSS.enable")
                    observations[route]["contrast"] = scan(page, url, "/stepper", session)
                finally:
                    session.detach()
        finally:
            page.close()
    return observations


def workspace(browser, url, cycles):
    page = open_page(browser, url, "tabs")
    try:
        queue = page.get_by_test_id("tab-queue")
        quote = queue.get_by_role("tab", name="Orçamento")
        quote.click()
        note = queue.locator("#quote-note")
        note.fill("NV12")
        quote.press("Delete")
        page.get_by_test_id("queue-status").filter(has_text="Salve").wait_for()
        original = note.element_handle()
        for cycle in range(cycles):
            forward = cycle % 2 == 0
            quote.press("Control+Shift+" + ("ArrowRight" if forward else "ArrowLeft"))
            queue.locator('[role=tab]').nth(2 if forward else 1).get_by_text("Orçamento").wait_for()
        stable = note.evaluate("(el, original) => el === original && el.value === 'NV12'", original)
        original.dispose()
        queue.get_by_role("button", name="Salvar").click()
        quote.press("Delete")
        note.wait_for(state="detached")
        return {"moves": cycles, "preserved_input": stable, "removed_after_save": note.count() == 0}
    finally:
        page.close()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("baseline", type=Path)
    parser.add_argument("current", type=Path)
    parser.add_argument("axe", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cycles", type=int, default=200)
    parser.add_argument("--keyboard-only", action="store_true",
                        help="Repeat five paired runs on idle hardware and write a separate report.")
    args = parser.parse_args()
    if not 10 <= args.cycles <= 5000:
        parser.error("Choose 10 to 5000 cycles")
    with sync_playwright() as pw, serve(args.baseline) as base, serve(args.current) as current:
        browser = pw.chromium.launch()
        origins = {"NV06": base, "NV12": current}
        if args.keyboard_only:
            runs = [tabs(browser, origins if index % 2 == 0 else dict(reversed(origins.items())))
                    for index in range(5)]
            browser.close()
            medians = {key: statistics.median(ms for run in runs for ms in run[key]["ms_per_50"])
                       for key in origins}
            timings = {"chromium": browser.version, "median_ms_per_50": medians, "runs": runs}
            args.output.write_bytes((json.dumps(timings, indent=2) + "\n").encode())
            if any(run[key]["rtl_arrow_left_index"] != 1 for run in runs for key in origins):
                raise SystemExit("Check tab direction")
            return
        result = {"chromium": browser.version, "cycles": args.cycles, "tabs": tabs(browser, origins)}
        for label, url in origins.items():
            result[label] = {"routes": inspect(browser, url, args.axe.resolve(strict=True))}
        for label, url in origins.items():
            result[label]["menu"] = branches(browser, url, args.cycles)
            result[label]["tab_retention"] = tab_retention(browser, url, args.cycles)
        result["NV12"]["queue"] = workspace(browser, current, args.cycles)
        browser.close()
    args.output.write_bytes((json.dumps(result, indent=2) + "\n").encode())
    final = result["NV12"]
    if not all(final["queue"].values()):
        raise SystemExit("Check workspace identity and close behavior")
    for route, data in final["routes"].items():
        if not all(data["controls"].values()):
            raise SystemExit(f"Missing controls in {route}")
        if data["axe"]["violations"]:
            raise SystemExit(f"Accessibility findings in {route}")
    contrast = final["routes"]["stepper"]["contrast"]
    if len(contrast) != 4 or any(sample["findings"] for pair in contrast.values() for sample in pair.values()):
        raise SystemExit("Check stepper text contrast across interactive states")
    for profile in (final["menu"]["retention"], final["tab_retention"]):
        if profile["growing"] or any(row["alive"] for row in profile["samples"]):
            raise SystemExit("Check retained navigation elements")
    if result["tabs"]["NV12"]["rtl_arrow_left_index"] != 1 or not final["menu"]["arrow_expanded"]:
        raise SystemExit("Check directional navigation")


if __name__ == "__main__":
    main()
