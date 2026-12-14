"""Report axe findings per catalog route. A route can host several components."""
import argparse
from collections import defaultdict
from functools import partial
from http.server import ThreadingHTTPServer
import json
import re
from pathlib import Path
from threading import Thread

from playwright.sync_api import sync_playwright
from playground_coverage import inspect_editor
from serve_github_pages import GitHubPagesRequestHandler


def inspect(page, url, axe):
    response = page.goto(url, wait_until="domcontentloaded")
    if not response or response.status != 200:
        raise RuntimeError(f"Unexpected response for {url}")
    page.locator("h1").first.wait_for(state="attached")
    page.evaluate("document.fonts.ready.then(() => true)")
    page.add_script_tag(path=str(axe))
    return page.evaluate("""async () => {
        function describe(node) {
            const el = node.element;
            if (!el || !el.getBoundingClientRect) return null;
            const rect = el.getBoundingClientRect();
            const style = getComputedStyle(el);
            return {
                reason: node.failureSummary,
                columns: el.matches('table') ? {
                    headers: el.tHead?.rows[0]?.cells.length ?? 0,
                    bodyWidths: [...new Set(Array.from(el.tBodies).flatMap(body =>
                        Array.from(body.rows, row => Array.from(row.cells).reduce((n, c) => n + c.colSpan, 0))))],
                    emptyColumns: Array.from(el.tHead?.rows[0]?.cells ?? [])
                        .filter(h => !Array.from(el.tBodies).some(body => Array.from(body.rows)
                            .some(row => row.cells[h.cellIndex]?.textContent.trim()))).length
                } : undefined,
                tag: el.localName, role: el.getAttribute('role'),
                labels: el.labels ? el.labels.length : null,
                width: Math.round(rect.width), height: Math.round(rect.height),
                color: style.color, background: style.backgroundColor,
                checks: [...node.any, ...node.all, ...node.none].map(check => check.id)
            };
        }
        const report = await axe.run(document, {
            elementRef: true,
            runOnly: { type: 'tag', values: ['wcag2a','wcag2aa','wcag21a','wcag21aa','wcag22aa'] },
            resultTypes: ['violations','incomplete']
        });
        return {
            engine: report.testEngine.version,
            requiresReview: report.incomplete.map(rule => rule.id),
            reviewEvidence: report.incomplete.map(rule => ({
                id: rule.id, count: rule.nodes.length,
                observations: rule.nodes.map(describe),
                targets: rule.nodes.slice(0, 5).map(n => n.target.map(selector =>
                    String(selector).replace(/#[a-zA-Z0-9_-]{12,}/g, '#generated').replace(/_bl_[0-9]+/g, '_bl_generated')))
            })),
            violations: report.violations.map(rule => ({
                id: rule.id, impact: rule.impact, count: rule.nodes.length,
                examples: rule.nodes.slice(0, 3).map(n => n.target)
            }))
        };
    }""")


def inspect_playground(page, url, axe, components, coverage):
    initial = inspect(page, url, axe)
    source = Path("src/Forneria.Demo/Forneria.Demo.Pages/Pages/Showcase/Foundations/CatalogPlayground.razor")
    names = re.findall(r'case "(Omni\w+)"', source.read_text(encoding="utf-8"))
    if not names or len(names) != len(set(names)):
        raise ValueError("Missing or duplicate direct previews")
    results = {"initial": initial["violations"]}
    selector = page.get_by_role("combobox", name="Componente", exact=True)
    for name in names:
        selector.select_option(name)
        scope = page.locator(f".preview[data-component='{name}']")
        scope.wait_for()
        coverage[name] = inspect_editor(scope, components[name])
        results[name] = scan_scope(scope)
    return results


def scan_scope(scope):
    return scope.evaluate("""async element => {
        const report = await axe.run(element, {
            runOnly: { type: 'tag', values: ['wcag2a','wcag2aa','wcag21a','wcag21aa','wcag22aa'] }
        });
        return report.violations.map(rule => ({id: rule.id, targets: rule.nodes.map(n => n.target)}));
    }""")


def inspect_states(page):
    from playwright.sync_api import expect

    panel = page.get_by_test_id("catalog-playground")
    selector = panel.get_by_role("combobox", name="Componente", exact=True)
    results = {}

    def select(name):
        selector.select_option("Omni" + name)
        preview = panel.locator(f'.preview[data-component="Omni{name}"]')
        preview.wait_for()
        return preview

    preview = select("DataFilter")
    preview.locator(".omni-datafilter-add-primary").hover()
    results["filter-hover"] = scan_scope(preview)

    preview = select("MentionInput")
    field = preview.locator("textarea")
    field.fill("Olá @An")
    expect(preview.get_by_role("option")).to_have_count(1)
    results["mention-options"] = scan_scope(preview)
    field.press("Enter")
    expect(field).to_have_value("Olá @Ana ")

    preview = select("Masonry")
    panel.locator("[data-editor=template] input").check()
    expect(preview.locator("strong").first).to_be_visible()
    results["masonry-highlight"] = scan_scope(preview)

    preview = select("RequiredValidator")
    preview.get_by_role("button", name="Validar", exact=True).click()
    expect(panel.locator("output").last).to_contain_text("OnInvalidSubmit")
    results["required-empty"] = scan_scope(preview)

    preview = select("DataGridColumn")
    editor = panel.locator("[data-editor=collection]")
    editor.locator("input").fill("Natal; Olinda")
    editor.get_by_text("Aplicar lista").click()
    expect(preview.locator("tbody")).to_contain_text("Olinda")
    results["column-edited"] = scan_scope(preview)

    preview = select("CheckBoxList")
    preview.get_by_text("Manaus", exact=True).click()
    expect(panel.locator("output")).to_contain_text("Manaus")
    results["cities-checked"] = scan_scope(preview)

    preview = select("BottomSheet")
    opener = preview.get_by_role("button", name="Ver detalhes")
    opener.press("Enter")
    sheet = page.locator("[data-omni-sheet]")
    expect(sheet.locator(":focus")).to_have_count(1)
    results["sheet-open"] = scan_scope(sheet)
    page.keyboard.press("Escape")
    expect(sheet).to_have_count(0)
    expect(opener).to_be_focused()

    preview = select("MenuItem")
    preview.get_by_text("Arquivar", exact=True).click()
    dialog = page.get_by_role("dialog").or_(page.get_by_role("alertdialog")).first
    expect(dialog).to_be_visible()
    results["archive-dialog"] = scan_scope(dialog)
    page.keyboard.press("Escape")
    expect(panel.locator("output")).to_have_text("Operação cancelada")

    preview = select("ThinkingBlock")
    preview.get_by_text("Etapas", exact=True).click()
    expect(preview.get_by_text("Conferência de disponibilidade")).to_be_visible()
    results["steps-expanded"] = scan_scope(preview)

    preview = select("Stepper")
    preview.get_by_role("button", name="Avançar").press("Enter")
    expect(preview).to_contain_text("Confira o endereço")
    results["stepper-last"] = scan_scope(preview)

    preview = select("Carousel")
    preview.get_by_role("button", name="Próxima etapa").press("Enter")
    expect(panel.locator("[data-parameter=SelectedIndex] input")).to_have_value("1")
    results["carousel-next"] = scan_scope(preview)

    preview = select("Overlay")
    preview.get_by_role("button", name="Abrir camada").press("Enter")
    close = preview.get_by_role("button", name="Fechar camada")
    expect(close).to_be_visible()
    results["overlay-open"] = scan_scope(preview)
    close.press("Enter")
    expect(close).to_be_hidden()

    preview = select("Form")
    preview.get_by_role("button", name="Validar").click()
    expect(preview).to_contain_text("Informe o nome.")
    results["form-invalid"] = scan_scope(preview)

    preview = select("ConfirmPrompt")
    preview.get_by_role("textbox").fill("ARQUIVAR")
    expect(preview.get_by_role("button", name="Confirmar")).to_be_enabled()
    results["confirmation-enabled"] = scan_scope(preview)

    preview = select("Tabs")
    preview.get_by_text("Entrega", exact=True).click()
    expect(preview.get_by_text("Saiu para entrega")).to_be_visible()
    results["second-tab"] = scan_scope(preview)

    preview = select("Accordion")
    preview.get_by_role("button", name="Resumo").click()
    expect(preview.get_by_role("button", name="Resumo")).to_have_attribute("aria-expanded", "true")
    results["accordion-expanded"] = scan_scope(preview)

    preview = select("Popover")
    preview.get_by_text("Ações").click()
    expect(preview.get_by_text("Arquivar", exact=True)).to_be_visible()
    results["popover-open"] = scan_scope(preview)
    page.keyboard.press("Escape")

    preview = select("Password")
    toggle = preview.get_by_role("button")
    toggle.press("Space")
    expect(toggle).to_have_attribute("aria-pressed", "true")
    results["password-visible"] = scan_scope(preview)
    toggle.press("Space")
    expect(toggle).to_have_attribute("aria-pressed", "false")

    preview = select("TagInput")
    entry = preview.get_by_role("combobox")
    entry.focus()
    entry.press("ArrowDown")
    active = preview.locator('[role=option][aria-selected=true]')
    expect(active).to_have_text("Curitiba")
    expect(entry).to_have_attribute("aria-activedescendant", active.get_attribute("id"))
    results["suggestion-active"] = scan_scope(preview)
    entry.press("Enter")
    expect(preview.locator(".omni-taginput-chip")).to_have_text("Curitiba")
    results["tag-added"] = scan_scope(preview)
    entry.press("Backspace")
    expect(preview.locator(".omni-taginput-chip")).to_have_count(0)
    entry.press("Escape")
    expect(entry).to_have_attribute("aria-expanded", "false")
    results["suggestions-closed"] = scan_scope(preview)

    preview = select("SegmentedControl")
    preview.get_by_text("Semana", exact=True).click()
    expect(panel.locator("output")).to_contain_text("Semana")
    results["period-selected"] = scan_scope(preview)

    preview = select("Kanban")
    preview.locator("input").first.fill("Emitir")
    expect(preview).not_to_contain_text("Conferir estoque")
    expect(preview).to_contain_text("Emitir nota")
    results["kanban-filtered"] = scan_scope(preview)

    preview = select("Gantt")
    preview.locator(".omni-gantt-bar").first.click()
    expect(panel.locator("output")).to_contain_text("TaskClick · Planejamento")
    results["gantt-selected"] = scan_scope(preview)

    preview = select("Virtualize")
    panel.locator("[data-editor=volume] select").select_option("100")
    expect(panel.locator("output")).to_contain_text("Items · 100")
    expect(preview).to_contain_text("Produto 0001")
    preview.evaluate("""root => {
        const scroller = [...root.querySelectorAll('*')].find(el => el.scrollHeight > el.clientHeight + 500);
        scroller.scrollTop = scroller.scrollHeight;
    }""")
    expect(preview).to_contain_text("Produto 0100")
    expect(preview).not_to_contain_text("Produto 0101")
    results["virtualized-end"] = scan_scope(preview)
    return results


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("site", type=Path)
    parser.add_argument("axe", type=Path)
    parser.add_argument("--engine", choices=["chromium", "firefox", "webkit"], default="chromium")
    parser.add_argument("--mobile", action="store_true")
    parser.add_argument("--touch", action="store_true", help="Emulate touch input, not a physical device")
    parser.add_argument("--forced-colors", action="store_true")
    parser.add_argument("--width", type=int, choices=[320, 360, 640, 1280, 1366])
    parser.add_argument("--routes", nargs="+")
    parser.add_argument("--playground", action="store_true")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    catalog = json.loads(Path("docs/components.json").read_text(encoding="utf-8-sig"))
    routes = defaultdict(list)
    for component in catalog["components"]:
        routes[component["showcaseRoute"]].append(component["name"])
    width = args.width or (360 if args.mobile else 1366)
    output = args.output or Path(f"artifacts/accessibility-{args.engine}-{width}.json")
    output.parent.mkdir(exist_ok=True)
    selected = args.routes or sorted(routes)
    if set(selected) - routes.keys():
        parser.error("Unknown route in the requested catalog")
    handler = partial(GitHubPagesRequestHandler, directory=str(args.site.resolve(strict=True)),
                      path_base="/Omni.Blazor/")
    with ThreadingHTTPServer(("127.0.0.1", 0), handler) as server, sync_playwright() as pw:
        thread = Thread(target=server.serve_forever)
        thread.start()
        try:
            browser = getattr(pw, args.engine).launch()
            page = browser.new_page(locale="pt-BR", reduced_motion="reduce", has_touch=args.touch,
                                    forced_colors="active" if args.forced_colors else "none",
                                    viewport={"width": width, "height": 900})
            page.set_default_timeout(15000)
            if args.playground:
                url = f"http://127.0.0.1:{server.server_port}/Omni.Blazor/showcase/playground"
                coverage = {}
                components = {entry["name"]: entry for entry in catalog["components"]}
                results = inspect_playground(page, url, args.axe.resolve(strict=True), components, coverage)
                output.with_suffix(".coverage.json").write_text(json.dumps(coverage, indent=2) + "\n", encoding="utf-8")
                output.write_text(json.dumps(results, indent=2), encoding="utf-8")
                states = inspect_states(page)
                output.with_suffix(".states.json").write_text(json.dumps(states, indent=2) + "\n", encoding="utf-8")
                print(len(results) - 1, "direct previews and", len(states), "states checked")
                return int(any(results.values()) or any(states.values()))
            results = {}
            for route in selected:
                url = f"http://127.0.0.1:{server.server_port}/Omni.Blazor{route}"
                results[route] = {"catalog": routes[route]}
                try:
                    results[route].update(inspect(page, url, args.axe.resolve(strict=True)))
                except Exception as error:
                    results[route]["error"] = type(error).__name__
                    print(f"{route}: {error}", flush=True)
                output.write_text(json.dumps(results, indent=2), encoding="utf-8")
            browser.close()
            print(f"{len(results)} routes, {sum(bool(r.get('violations')) for r in results.values())} with findings.")
            return int(any("error" in entry for entry in results.values()))
        finally:
            server.shutdown()
            thread.join()


if __name__ == "__main__":
    raise SystemExit(main())
