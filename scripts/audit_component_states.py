"""Screen visible catalog samples in Chromium. Complex surfaces require manual review."""
import argparse
import json
from pathlib import Path

from playwright.sync_api import Error, sync_playwright

ROOT = Path(__file__).resolve().parents[1]
SAMPLE = Path(__file__).with_name("component_contrast.js").read_text(encoding="utf-8")


def scan(page, origin, route, session):
    response = page.goto(origin.rstrip("/") + route)
    if not response or not response.ok:
        raise RuntimeError(f"Cannot load {route}")
    page.wait_for_function("window.__auditReady === true")
    if not page.evaluate("getComputedStyle(document.documentElement).getPropertyValue('--omni-fg').trim()"):
        raise RuntimeError(f"Missing Omni styles at {route}")
    page.evaluate("document.fonts.ready.then(() => true)")
    page.add_style_tag(content="*,*::before,*::after { transition:none!important; animation:none!important }")
    result = {}
    # Sample one enabled control per class signature, without activating application actions.
    page.evaluate("""() => {
        const seen = new Set();
        for (const el of document.querySelectorAll('.omni-section-demo :is(button,input,textarea,a,[tabindex])')) {
            const key = el.localName + el.className;
            if (!el.offsetWidth || seen.has(key) || el.matches(':disabled,[aria-disabled=true]')) continue;
            seen.add(key);
            el.dataset.auditSample = 'true';
        }
    }""")
    root = session.send("DOM.getDocument")["root"]["nodeId"]
    ids = session.send("DOM.querySelectorAll", {"nodeId": root, "selector": "[data-audit-sample]"})["nodeIds"]
    for state, pseudo in (("rest", []), ("hover", ["hover"]), ("focus", ["focus", "focus-visible"]), ("active", ["hover", "active"])):
        if state != "rest":
            if not ids:
                break
            for node in ids:
                session.send("CSS.forcePseudoState", {"nodeId": node, "forcedPseudoClasses": pseudo})
        result[state] = {theme: page.evaluate(SAMPLE, theme) for theme in ("light", "dark")}
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("origin")
    parser.add_argument("output", type=Path)
    parser.add_argument("--routes", nargs="+")
    args = parser.parse_args()
    catalog = json.loads((ROOT / "docs/components.json").read_text(encoding="utf-8"))
    routes = sorted({c["showcaseRoute"] for c in catalog["components"] if "playground" not in c["showcaseRoute"]})
    if args.routes and set(args.routes) - set(routes):
        parser.error("Only catalog routes outside the Playground are supported")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    results = {}
    with sync_playwright() as pw:
        browser = pw.chromium.launch()
        page = browser.new_page(locale="pt-BR", reduced_motion="reduce")
        page.set_default_timeout(15000)
        page.add_init_script("""document.addEventListener('focusin', event => {
            if (event.target.tagName === 'H1') window.__auditReady = true;
        }, true)""")
        session = page.context.new_cdp_session(page)
        session.send("DOM.enable")
        session.send("CSS.enable")
        for route in args.routes or routes:
            try:
                results[route] = scan(page, args.origin, route, session)
            except Error as error:
                # A deferred render may replace a sampled node between CDP calls.
                # Retry the entire route once, never drop a control or state silently.
                if "Could not find node with given id" not in str(error):
                    raise
                results[route] = scan(page, args.origin, route, session)
            args.output.write_text(json.dumps(results, indent=2), encoding="utf-8")
        browser.close()
    failed = [route for route, states in results.items()
              if any(sample["findings"] for themes in states.values() for sample in themes.values())]
    print(f"Scanned {len(results)} routes")
    if failed:
        raise SystemExit(f"Review contrast in {', '.join(failed)}. Details in {args.output}")


if __name__ == "__main__":
    main()
