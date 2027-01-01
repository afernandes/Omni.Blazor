"""Run axe on the published editing examples using the local WASM host."""
import argparse
import json
from pathlib import Path

from playwright.sync_api import sync_playwright
from measure_navigation import open_page, serve
from measure_navigation_depth import audit


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("axe", type=Path)
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--remaining", action="store_true", help="Audit ED19–ED24 examples")
    group.add_argument("--extended", action="store_true", help="Audit ED13–ED18 examples")
    group.add_argument("--forms", action="store_true", help="Audit FM01–FM06 examples")
    args = parser.parse_args()
    if args.forms:
        routes = ("form-validation", "data-form", "data-form-wizard", "formfield", "stepper")
    elif args.remaining:
        routes = ("recurrence-editor", "qty-stepper", "slider-rating", "checkbox-switch-radio",
                  "security-code", "taginput", "prompt-input", "signature-pad", "virtual-keyboard",
                  "html-editor", "data-form")
    elif args.extended:
        routes = ("label-link", "selection-extras", "select", "entity-picker", "colorpicker", "mention-input")
    else:
        routes = ("numeric", "textbox", "checkbox-switch-radio", "select",
                  "selection-extras", "datepicker", "form-validation")
    axe = args.axe.resolve(strict=True)
    with sync_playwright() as pw, serve(args.site) as url:
        browser = pw.chromium.launch()
        results = {"chromium": browser.version, "axe": {}}
        for route in routes:
            page = open_page(browser, url, route)
            try:
                page.add_script_tag(path=str(axe))
                page.evaluate("document.fonts.ready.then(() => true)")
                results["axe"][route] = audit(page)
            finally:
                page.close()
        browser.close()
    args.output.write_bytes((json.dumps(results, indent=2) + "\n").encode())


if __name__ == "__main__":
    main()
