using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class BusinessEvolutionBrowserTests(BrowserFixture fixture)
{
    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }

    [Fact]
    public async Task Spreadsheet_EditFormula_UpdatesDependentTotal()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "spreadsheet");
        var sheet = page.Locator(".omni-spreadsheet");
        var first = sheet.Locator("td[data-range-row='1'][data-range-column='2']");
        await sheet.ScrollIntoViewIfNeededAsync();
        await Expect(first).ToHaveTextAsync("12");
        await first.HoverAsync();
        await first.ClickAsync();
        await Expect(first).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(sheet.GetByLabel("Fórmula")).ToHaveValueAsync("12");
        await sheet.GetByLabel("Fórmula").FillAsync("=IF(TRUE,2+2,1/0)");
        await sheet.GetByLabel("Fórmula").PressAsync("Enter");
        await Expect(first).ToHaveTextAsync("4");
        await Expect(sheet.Locator("td[data-range-row='1'][data-range-column='4']")).ToContainTextAsync("18");
    }

    [Fact]
    public async Task Dashboard_HideAndSave_RestoresOnNavigation()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "dashboard");
        var panel = page.Locator(".omni-dashboard");
        await panel.Locator("button").First.ClickAsync();
        await panel.GetByRole(AriaRole.Checkbox, new() { Name = "Vendas" }).UncheckAsync();
        await Expect(panel.Locator(".dashboard-tile")).ToHaveCountAsync(2);
        await panel.GetByRole(AriaRole.Button, new() { Name = "Salvar" }).ClickAsync();
        await Expect(panel.Locator("output")).ToHaveTextAsync("✓");
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(panel.Locator(".dashboard-tile")).ToHaveCountAsync(2);
    }

    [Fact]
    public async Task Report_ExportCsv_DownloadsEveryPageInOrder()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "report-viewer");
        var viewer = page.Locator(".omni-report-viewer");
        await Expect(viewer.Locator("article")).ToContainTextAsync("Produto 01");
        var file = await page.RunAndWaitForDownloadAsync(() => viewer.GetByText("Baixar CSV").ClickAsync());
        Assert.Equal("report.csv", file.SuggestedFilename);
        await using var stream = await file.CreateReadStreamAsync();
        using var reader = new StreamReader(stream);
        var lines = (await reader.ReadToEndAsync(TestContext.Current.CancellationToken)).Split("\r\n");
        Assert.Equal("Produto;Quantidade", lines[0]);
        Assert.Equal(Enumerable.Range(1, 40).Select(n => $"Produto {n:00};{n * 4}"), lines.Skip(1));
    }

    [Fact]
    public async Task Report_SearchAndZoom_LoadsMatchingPage()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "report-viewer");
        var viewer = page.Locator(".omni-report-viewer");
        await viewer.Locator("input").FillAsync("Produto 23");
        await viewer.Locator("header button").Nth(4).ClickAsync();
        await Expect(viewer.Locator("mark")).ToContainTextAsync("Produto 23");
        await viewer.Locator("header button").Nth(3).ClickAsync();
        await Expect(viewer.Locator("article")).ToHaveAttributeAsync("style", "font-size:125%");
    }

    [Fact]
    public async Task Studio_AdvancedTokens_RestoresSavedRevision()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "theme-picker");
        var panel = page.GetByTestId("theme-studio");
        await panel.GetByRole(AriaRole.Combobox, new() { Name = "Curva" }).ChooseAsync("linear");
        await panel.GetByText("Guardar versão").ClickAsync();
        await panel.GetByText("Código e importação").ClickAsync();
        var css = panel.GetByLabel("CSS do tema");
        Assert.Contains("--omni-control-timing: linear", await css.InputValueAsync());
        await panel.GetByText("Versão anterior").ClickAsync();
        await Expect(css).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("--omni-control-timing: ease;"));
        var file = await page.RunAndWaitForDownloadAsync(() => panel.GetByText("Baixar SCSS").ClickAsync());
        Assert.Equal("theme.scss", file.SuggestedFilename);
    }

    [Fact]
    public async Task Catalog_TypedParameters_GeneratesEscapedMarkup()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "playground");
        var panel = page.GetByTestId("catalog-playground");
        await panel.GetByLabel("Text", new() { Exact = true }).FillAsync("Pedido <1>");
        await Expect(panel.Locator(".preview button")).ToContainTextAsync("Pedido <1>");
        await panel.Locator(".preview button").ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("OnClick");
        var snippet = panel.GetByRole(AriaRole.Textbox, new() { Name = "Trecho Razor", Exact = true });
        Assert.Contains("&lt;1&gt;", await snippet.InputValueAsync());
        await panel.GetByRole(AriaRole.Combobox, new() { Name = "Componente", Exact = true }).SelectOptionAsync("OmniDataGrid");
        await Expect(snippet).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^<OmniDataGrid"));
    }

    [Fact]
    public async Task Draft_LayoutAndStorage_RestoresValidDraft()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "data-form");
        var panel = page.GetByTestId("order-draft");
        await panel.GetByLabel("Preço antes da quantidade").CheckAsync();
        await panel.Locator("summary").ClickAsync();
        await Expect(panel.Locator("textarea")).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("priceFirst.*true"));
        await panel.GetByText("Salvar rascunho").ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Rascunho salvo");
        await panel.GetByText("Recuperar rascunho").ClickAsync();
        await Expect(panel.Locator("output")).ToContainTextAsync("Rascunho recuperado");
    }

    [Fact]
    public async Task Designer_PaletteAndInvalidImport_PreservesGraph()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "workflow-designer");
        await page.Locator("[data-omni-workflow-kind='Temporizador']").ClickAsync();
        await page.GetByText("Simular ordem").ClickAsync();
        await Expect(page.GetByText("Ordem simulada", new() { Exact = false })).ToContainTextAsync("Temporizador");
        await page.GetByText("Importar documento").ClickAsync();
        await page.GetByLabel("Documento JSON").FillAsync("{}");
        await page.GetByText("Importar fluxo").ClickAsync();
        await Expect(page.GetByText("Documento inválido.")).ToBeVisibleAsync();
        await page.GetByText("Simular ordem").ClickAsync();
        await Expect(page.GetByText("Ordem simulada", new() { Exact = false })).ToContainTextAsync("Temporizador");
    }

    [Fact]
    public async Task Spreadsheet_ChangingAccessAndBars_PreservesProtectedDataAndSelection()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "spreadsheet");
        var sheet = page.Locator(".omni-spreadsheet");
        var formula = sheet.GetByLabel("Fórmula", new() { Exact = true });
        var amount = sheet.Locator("td[data-range-row='1'][data-range-column='2']");
        await BrowserFixture.PositionControlAsync(amount);
        await amount.ClickAsync();
        await Expect(formula).ToHaveValueAsync("12");
        await page.GetByText("Somente leitura", new() { Exact = true }).First.ClickAsync();
        await Expect(formula).Not.ToBeEditableAsync();
        await Expect(sheet.Locator("[data-range-paste]")).ToHaveCountAsync(0);
        await BrowserFixture.PositionControlAsync(amount);
        await amount.ClickAsync();
        await page.Keyboard.PressAsync("F2");
        await Expect(amount.Locator("input")).ToHaveCountAsync(0);
        await Expect(sheet.Locator(".sheet-bar button")).ToBeDisabledAsync();
        await page.GetByText("Barra de ferramentas", new() { Exact = true }).First.ClickAsync();
        await Expect(sheet.Locator(".sheet-tools")).ToHaveCountAsync(0);
        await page.GetByText("Barra de fórmulas", new() { Exact = true }).First.ClickAsync();
        await Expect(sheet.Locator(".sheet-bar")).ToHaveCountAsync(0);
        await Expect(amount).ToHaveTextAsync("12");
        await page.GetByText("Barra de fórmulas", new() { Exact = true }).First.ClickAsync();
        await Expect(formula).ToHaveValueAsync("12");
    }

    [Fact]
    public async Task Spreadsheet_InternalCopyAndSize_TranslatesFormulaAndFitsColumn()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "spreadsheet");
        var sheet = page.Locator(".omni-spreadsheet");
        var formula = sheet.GetByLabel("Fórmula", new() { Exact = true });
        var source = sheet.Locator("td[data-range-row='1'][data-range-column='4']");
        var target = sheet.Locator("td[data-range-row='2'][data-range-column='4']");
        await BrowserFixture.PositionControlAsync(source);
        await source.ClickAsync();
        await Expect(formula).ToHaveValueAsync("=ROUND(B2*C2,2)");
        await sheet.GetByText("Copiar na planilha", new() { Exact = true }).ClickAsync();
        await BrowserFixture.PositionControlAsync(target);
        await target.ClickAsync();
        await Expect(formula).ToHaveValueAsync("");
        await sheet.GetByText("Colar na planilha", new() { Exact = true }).ClickAsync();
        await Expect(formula).ToHaveValueAsync("=ROUND(B3*C3,2)");
        await page.GetByText("Redimensionar", new() { Exact = true }).First.ClickAsync();
        var width = await target.EvaluateAsync<double>("e => e.getBoundingClientRect().width");
        await sheet.GetByText("Ajustar ao conteúdo", new() { Exact = true }).ClickAsync();
        await Expect(target).ToHaveAttributeAsync("aria-selected", "true");
        await page.WaitForFunctionAsync("""
            width => document.querySelector(".omni-spreadsheet td[data-range-row='2'][data-range-column='4']")
                ?.getBoundingClientRect().width < width
            """, width, new() { Timeout = 5000 });
        var quantity = sheet.Locator("td[data-range-row='2'][data-range-column='2']");
        await BrowserFixture.PositionControlAsync(quantity);
        await quantity.ClickAsync();
        await Expect(formula).ToHaveValueAsync("");
        await formula.FillAsync("1001");
        await sheet.Locator(".sheet-bar button").ClickAsync();
        await Expect(sheet.Locator("output")).ToHaveTextAsync("Informe uma quantidade entre 0 e 1000.");
    }

    [Fact]
    public async Task Spreadsheet_RangeView_MapsEditsToTheOriginalRow()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "spreadsheet");
        var sheet = page.Locator(".omni-spreadsheet");
        var cell = sheet.Locator("td[data-range-row='1'][data-range-column='2']");
        await BrowserFixture.PositionControlAsync(cell);
        await cell.ClickAsync();
        var formula = sheet.GetByLabel("Fórmula", new() { Exact = true });
        await Expect(formula).ToHaveValueAsync("12");
        await page.GetByText("Intervalo", new() { Exact = true }).First.ClickAsync();
        await sheet.GetByLabel("Intervalo de linhas").FillAsync("A2:D5");
        await sheet.GetByLabel("Texto do filtro").FillAsync("12");
        await sheet.GetByText("Ordem crescente", new() { Exact = true }).ClickAsync();
        await Expect(sheet.Locator("td[data-range-column='2']")).ToHaveCountAsync(1);
        await Expect(sheet.Locator(".sheet-bar label")).ToHaveTextAsync("B2");
        await formula.FillAsync("15");
        await sheet.Locator(".sheet-bar button").ClickAsync();
        await Expect(sheet.Locator("td[data-range-column='2']")).ToHaveTextAsync("15");
        await sheet.Locator(".sheet-view").GetByText("Limpar", new() { Exact = true }).ClickAsync();
        await Expect(cell).ToHaveTextAsync("15");
    }

    [Fact]
    public async Task Spreadsheet_Keyboard_NavigatesVirtualEdgesAndExtendsSelection()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "spreadsheet");
        var sheet = page.Locator(".omni-spreadsheet");
        var host = sheet.Locator(".omni-grid-scroller");
        var cell = sheet.Locator("td[data-range-row='1'][data-range-column='2']");
        await BrowserFixture.PositionControlAsync(cell);
        await cell.ClickAsync();
        await Expect(cell).ToHaveAttributeAsync("aria-selected", "true");
        await host.PressAsync("Shift+Home");
        await Expect(sheet.Locator("td[aria-selected=true]")).ToHaveCountAsync(2);
        await host.PressAsync("Control+End");
        await Expect(sheet.Locator(".sheet-bar label")).ToHaveTextAsync("CV1000");
        await Expect(sheet.Locator("td[data-range-row='999'][data-range-column='100']")).ToBeVisibleAsync();
        await host.PressAsync("Control+Home");
        await Expect(sheet.Locator(".sheet-bar label")).ToHaveTextAsync("A1");
        await Expect(sheet.Locator("td[data-range-row='0'][data-range-column='1']")).ToBeVisibleAsync();
        await host.PressAsync("PageDown");
        await Expect(sheet.Locator(".sheet-bar label")).Not.ToHaveTextAsync("A1");
        await host.PressAsync("PageUp");
        await Expect(sheet.Locator(".sheet-bar label")).ToHaveTextAsync("A1");
    }

    [Fact]
    public async Task Spreadsheet_TransferAcrossSheets_PreservesReferencesAndUndo()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "spreadsheet");
        var sheet = page.Locator(".omni-spreadsheet");
        var source = sheet.Locator("td[data-range-row='1'][data-range-column='2']");
        await BrowserFixture.PositionControlAsync(source);
        await source.ClickAsync();
        var formula = sheet.GetByLabel("Fórmula", new() { Exact = true });
        await Expect(formula).ToHaveValueAsync("12");
        await sheet.GetByText("Copiar na planilha", new() { Exact = true }).ClickAsync();
        await sheet.Locator(".sheet-tools .omni-select-trigger").First.ClickAsync();
        await page.GetByRole(AriaRole.Option, new() { Name = "Simulação" }).ClickAsync();
        await Expect(formula).ToHaveValueAsync("=Orçamento!D6");
        await sheet.GetByText("Colar na planilha", new() { Exact = true }).ClickAsync();
        await Expect(formula).ToHaveValueAsync("12");
        await sheet.GetByText("Desfazer", new() { Exact = true }).ClickAsync();
        await Expect(formula).ToHaveValueAsync("=Orçamento!D6");
    }

    [Fact]
    public async Task Spreadsheet_DesktopContrast_CompletesWithoutGridBoundsError()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(1366, 900);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/spreadsheet");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.Locator(".omni-spreadsheet")).ToBeVisibleAsync();
        await page.EvaluateAsync("document.fonts.ready.then(() => true)");
        var report = await page.RunAxe();
        Assert.DoesNotContain(report.Violations, rule => rule.Id == "color-contrast");
        Assert.DoesNotContain(report.Incomplete, rule => rule.Id == "color-contrast" && !rule.Nodes.Any());
        Assert.Contains(report.Passes, rule => rule.Id == "color-contrast");
    }
}
