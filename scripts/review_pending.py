"""Revisit the lot 55 axe findings on the published site without overriding axe."""
import argparse
import json
from functools import partial
from http.server import ThreadingHTTPServer
from pathlib import Path
from threading import Thread

from serve_github_pages import GitHubPagesRequestHandler


def review(page, url, axe, rules, captures=None):
    from check_text_contrast import TARGETS, inspect, prepare_probe

    page.goto(url)
    page.locator("h1").first.wait_for()
    page.evaluate("document.fonts.ready.then(() => true)")
    page.add_script_tag(path=str(axe))
    prepare_probe(page)
    report = page.evaluate("""async rules => {
        const report = await axe.run(document, {elementRef:true, runOnly:{type:'rule', values:rules}});
        let id = 0;
        for (const rule of report.incomplete) {
            if (rule.id !== 'color-contrast') continue;
            for (const node of rule.nodes) node.element.dataset.reviewTarget = id++;
        }
        return {
            violations: report.violations.map(r => r.id),
            incomplete: report.incomplete.map(r => ({rule:r.id, count:r.nodes.length}))
        };
    }""", rules)
    if "th-has-data-cells" in rules:
        table = page.locator('table[aria-colcount="100"]')
        report["headersLinked"] = table.evaluate("""table => {
            const headers = [...table.querySelectorAll("thead th[aria-colindex]")];
            const cells = [...table.querySelectorAll("tbody td[aria-colindex]")];
            return headers.length > 0 && headers.every(h => h.id && cells.some(c =>
                c.headers === h.id && c.textContent.trim() &&
                c.getAttribute('aria-colindex') === h.getAttribute('aria-colindex')));
        }""")
    report["samples"] = []
    targets = page.locator("[data-review-target]").all()
    route = url.rsplit("/", 1)[-1]
    if route == "scheduler" and not targets and any(
            rule["rule"] == "color-contrast" for rule in report["incomplete"]):
        report["supplementalSelector"] = TARGETS[route]
        targets = page.locator(TARGETS[route] + ":visible").all()
    for index, el in enumerate(targets):
        item = {"element": el.evaluate("el => el.localName")}
        for theme in ("light", "dark"):
            page.evaluate("theme => document.documentElement.dataset.theme = theme", theme)
            try:
                item[theme] = inspect(el)
                if captures:
                    el.screenshot(path=captures / f"{route}-{index}-{theme}.png", animations="disabled")
            except ValueError as error:
                item[theme] = {"unresolved": str(error)}
        report["samples"].append(item)
    return report


def main():
    from playwright.sync_api import sync_playwright

    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("axe", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--captures", type=Path, help="Save the reviewed elements in both themes")
    args = parser.parse_args()
    if args.captures:
        args.captures.mkdir(parents=True, exist_ok=True)
    baseline = Path(__file__).resolve().parents[1] / "docs/auditoria/evidencias/evolucao/revisao-55.json"
    pending = json.loads(baseline.read_text(encoding="utf-8"))["pending"]
    handler = partial(GitHubPagesRequestHandler, directory=str(args.site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    results = {}
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server, sync_playwright() as pw:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            browser = pw.chromium.launch()
            page = browser.new_page(locale="pt-BR", reduced_motion="reduce", viewport={"width": 1366, "height": 900})
            page.set_default_timeout(15000)
            for route, rules in pending.items():
                url = f"http://127.0.0.1:{server.server_port}/Omni.Blazor{route}"
                results[route] = review(page, url, args.axe, rules, args.captures)
                args.output.write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")
            browser.close()
        finally:
            server.shutdown()
            thread.join()
    return int(any(failed(report) for report in results.values()))


def failed(report):
    expected = sum(rule["count"] for rule in report["incomplete"] if rule["rule"] == "color-contrast")
    if "supplementalSelector" in report:
        if expected or not report["samples"]:
            return True
        expected = len(report["samples"])
    return bool(len(report["samples"]) != expected or report["violations"] or not report.get("headersLinked", True) or
                any(not sample[theme].get("passed") for sample in report["samples"]
                    for theme in ("light", "dark")))


if __name__ == "__main__":
    raise SystemExit(main())
