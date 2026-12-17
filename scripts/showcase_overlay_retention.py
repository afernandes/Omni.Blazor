"""Profile real showcase overlays in an already running Release host."""

import argparse
import json
from pathlib import Path

from overlay_retention import control, measure_cycles


def targets(page, origin, mode):
    route = {"drawer": "wireframes/drawer-variants", "context-menu": "data-grid-form"}.get(mode, mode)
    page.goto(f"{origin}/showcase/{route}")
    if mode == "drawer":
        group = page.get_by_role("group", name="Variante do Drawer")
        button = group.get_by_role("button", name="Temporary", exact=True)
        button.click()
        page.locator('.omni-drawer[data-variant="temporary"][inert]').first.wait_for(state="attached")
        # The aside remains mounted by design. Only the backdrop is transient.
        return page.locator(".omni-drawer-toggle").first, page.locator(".omni-drawer-backdrop")
    if mode == "context-menu":
        scope = page.get_by_test_id("data-grid-form-standalone")
        return scope.get_by_role("button", name="Mais ações", exact=True).first, page.locator(".omni-context-menu")
    label, selector = {
        "dialog": ("Modal pequeno (320px)", ".omni-dialog"),
        "bottom-sheet": ("Abrir bottom sheet (modal)", "[data-omni-sheet]"),
        "popover": ("Mais opções", ".omni-popover"),
    }[mode]
    return page.get_by_role("button", name=label, exact=True).first, page.locator(selector).first


def main():
    from playwright.sync_api import sync_playwright

    parser = argparse.ArgumentParser()
    parser.add_argument("origin")
    parser.add_argument("output", type=Path)
    parser.add_argument("--cycles", type=int, default=500)
    args = parser.parse_args()
    if not 10 <= args.cycles <= 5000:
        parser.error("Choose 10 to 5000 cycles")
    with sync_playwright() as pw:
        browser = pw.chromium.launch()
        result = {"chromium": browser.version, "cycles": args.cycles, "control": control(browser), "profiles": {}}
        for mode in ("dialog", "bottom-sheet", "popover", "drawer", "context-menu"):
            page = browser.new_page(locale="pt-BR", reduced_motion="reduce")
            try:
                trigger, popup = targets(page, args.origin.rstrip("/"), mode)
                readiness = {
                    "drawer": ".omni-drawer :focus",
                    "context-menu": ".omni-context-menu [role=menuitem]:focus",
                    "dialog": ".omni-dialog :focus",
                    "bottom-sheet": "[data-omni-sheet] :focus",
                }
                ready = page.locator(readiness[mode]) if mode in readiness else None
                profile = measure_cycles(page, trigger, popup, args.cycles, ready=ready, warmup=10)
                result["profiles"][mode] = profile
                args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
                print(mode, profile["delta"], flush=True)
            finally:
                page.close()
        browser.close()
    return int(any(profile["growing"] for profile in result["profiles"].values()))


if __name__ == "__main__":
    raise SystemExit(main())
