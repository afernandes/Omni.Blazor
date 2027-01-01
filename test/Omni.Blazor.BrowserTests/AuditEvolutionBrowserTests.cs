using System.Text;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class AuditEvolutionBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task PivotWorkflowEGrafico_ContratosIntegrados_PermitemNavegacaoERestauracao()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        List<string> browserErrors = [];
        page.PageError += (_, error) => browserErrors.Add(error);
        await page.GotoAsync(fixture.BaseUrl + "/showcase/pivot");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Sudeste", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(".omni-pivot-table > tbody > tr > th[scope=row]").Filter(new() { HasTextString = "São Paulo" })).ToBeVisibleAsync();

        await page.GotoAsync(fixture.BaseUrl + "/showcase/workflow-designer");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Salvar snapshot", Exact = true }).ClickAsync();
        await page.Locator(".omni-diagram-node").Filter(new() { HasTextString = "Aprovar pedido" }).ClickAsync();
        var name = page.GetByLabel("Nome", new() { Exact = true });
        try
        {
            await name.FillAsync("Aprovação revisada");
            await name.PressAsync("Tab");
        }
        catch (TimeoutException exception)
        {
            throw new InvalidOperationException(
                $"Workflow inspector unavailable. Browser errors: {string.Join(" | ", browserErrors)}. DOM: {await page.Locator(".omni-workflow-designer").InnerHTMLAsync()}", exception);
        }
        await Assertions.Expect(page.Locator(".omni-diff-viewer")).ToContainTextAsync("revisada");
        await page.GetByRole(AriaRole.Button, new() { Name = "Restaurar snapshot", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(".omni-diff-viewer")).Not.ToContainTextAsync("revisada");

        await page.GotoAsync(fixture.BaseUrl + "/showcase/chart");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var summary = page.Locator(".omni-chart-data summary").First;
        await summary.FocusAsync();
        await summary.PressAsync("Enter");
        var row = page.Locator(".omni-chart-data[open] tbody tr").First;
        await Assertions.Expect(summary).ToBeFocusedAsync();
        await Assertions.Expect(row).ToBeVisibleAsync();
        Assert.True(await row.EvaluateAsync<bool>("element => element.tabIndex < 0"));
        await summary.PressAsync("Tab");
        Assert.False(await row.EvaluateAsync<bool>("element => element.contains(document.activeElement)"));
    }

    [Fact]
    public async Task EditorUploadEGrid_InteracoesReais_PreservamEstadoEDados()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "/showcase/audit-regressions");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var editor = page.GetByTestId("draft-editor").Locator(".omni-he-content");
        await Assertions.Expect(editor).ToHaveAttributeAsync("contenteditable", "true");
        await editor.FillAsync("Rascunho preservado");
        // Trigger the parent without blurring/committing the editable surface.
        await page.GetByTestId("rerender-editor").EvaluateAsync("button => button.click()");
        await Assertions.Expect(editor).ToHaveTextAsync("Rascunho preservado");

        var upload = page.GetByTestId("retained-upload");
        await upload.Locator("input[type=file]:not([disabled])").SetInputFilesAsync(new FilePayload { Name = "a.txt", MimeType = "text/plain", Buffer = Encoding.UTF8.GetBytes("primeiro") });
        await Assertions.Expect(page.GetByTestId("file-contents")).ToHaveTextAsync("primeiro");
        await upload.Locator("input[type=file]:not([disabled])").SetInputFilesAsync(new FilePayload { Name = "b.txt", MimeType = "text/plain", Buffer = Encoding.UTF8.GetBytes("segundo") });
        await Assertions.Expect(page.GetByTestId("file-contents")).ToHaveTextAsync("primeiro|segundo");

        var field = page.GetByTestId("editable-grid").GetByRole(AriaRole.Textbox).First;
        await field.FocusAsync();
        await field.PressAsync("Home");
        await field.PressAsync("Space");
        await Assertions.Expect(field).ToHaveValueAsync(" AB");
        await field.PressAsync("ArrowDown");
        await Assertions.Expect(field).ToBeFocusedAsync();
    }

    [Fact]
    public async Task MentionInput_SelecaoETeclado_EmiteIdentidadeETexto()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "/showcase/mention-input");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator(".omni-mention-input textarea");
        await Assertions.Expect(input).ToHaveRoleAsync(AriaRole.Textbox);
        Assert.Null(await input.GetAttributeAsync("aria-controls"));
        await input.FillAsync("Olá @An");
        await Assertions.Expect(page.Locator(".omni-mention-input [role=option]")).ToHaveCountAsync(1);
        var choices = page.Locator(".omni-mention-input [role=listbox]");
        Assert.Equal(await choices.GetAttributeAsync("id"), await input.GetAttributeAsync("aria-controls"));
        var report = await page.Locator(".omni-mention-input").RunAxe();
        Assert.Empty(report.Violations.Select(rule => rule.Id));
        await input.PressAsync("Enter");
        await Assertions.Expect(input).ToHaveValueAsync("Olá @Ana ");
        // JS replaces the text before Blazor removes the suggestion list.
        await Assertions.Expect(choices).ToHaveCountAsync(0);
        Assert.Null(await input.GetAttributeAsync("aria-controls"));
        await Assertions.Expect(page.Locator("li").Filter(new() { HasTextString = "Ana — user-ana" })).ToHaveCountAsync(1);
        await input.FillAsync("Texto alterado");
        await Assertions.Expect(page.Locator("li").Filter(new() { HasTextString = "user-ana" })).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task DiffViewer_ParagrafoReformatado_DestacaUmaPalavraNosDoisLayouts()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "/showcase/diff-viewer");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var exemplo = page.Locator("[data-exemplo='Parágrafo reformatado']");
        var viewer = exemplo.Locator(".omni-diff-viewer");
        await Assertions.Expect(viewer.Locator("code")).ToHaveCountAsync(2);
        await Assertions.Expect(viewer.Locator("del")).ToHaveTextAsync("terça");
        await Assertions.Expect(viewer.Locator("ins")).ToHaveTextAsync("quinta");
        await exemplo.GetByText("Comparar lado a lado", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(viewer.Locator("code")).ToHaveCountAsync(1);
        await Assertions.Expect(viewer.Locator("del")).ToHaveTextAsync("terça");
        await Assertions.Expect(viewer.Locator("ins")).ToHaveTextAsync("quinta");
        await exemplo.GetByText("Ignorar quebras de linha", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(viewer.Locator("tbody tr").Nth(1)).ToBeVisibleAsync();
    }

    [Fact]
    public async Task DiffViewer_RevisaoDoPedido_AtualizaRegioesEPareamento()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "/showcase/diff-viewer");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var pedido = page.Locator(".diff-exemplo").First;
        var viewer = pedido.Locator(".omni-diff-viewer");
        var fold = viewer.GetByRole(AriaRole.Button);
        await Assertions.Expect(fold).ToHaveAttributeAsync("aria-expanded", "false");
        await fold.FocusAsync();
        await fold.PressAsync("Enter");
        await Assertions.Expect(fold).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(viewer).ToContainTextAsync("PEDIDO 2048");
        await Assertions.Expect(viewer.Locator("del")).ToHaveTextAsync("recebido");
        await pedido.GetByText("Parear linhas similares", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(viewer.Locator("del")).ToHaveCountAsync(0);
        await Assertions.Expect(viewer.Locator(".omni-diff-removed")).ToContainTextAsync("Status: recebido");
        await pedido.GetByText("Ignorar maiúsculas e minúsculas", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(viewer.Locator(".omni-diff-removed")).ToHaveCountAsync(2);
        await pedido.GetByText("Exatos", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(viewer.Locator(".omni-diff-removed")).ToHaveCountAsync(4);
    }

    [Fact]
    public async Task DiffViewer_LimitesETitulo_AtualizaPreviaDoExemplo()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "/showcase/diff-viewer");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var exemplo = page.Locator("[data-exemplo='Horário e SKU']");
        var viewer = exemplo.Locator(".omni-diff-viewer");
        await exemplo.Locator("summary").ClickAsync();
        foreach (string campo in new[] { "Máximo de caracteres por versão", "Máximo de células de comparação" })
        {
            var input = exemplo.GetByLabel(campo);
            await input.FillAsync("1");
            await input.PressAsync("Tab");
            await Assertions.Expect(viewer.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
            await input.FillAsync("1000");
            await input.PressAsync("Tab");
            await Assertions.Expect(viewer.Locator("table")).ToBeVisibleAsync();
        }
        var titulo = exemplo.GetByLabel("Título acessível");
        await titulo.FillAsync("Revisão de SKU");
        await titulo.PressAsync("Tab");
        await Assertions.Expect(viewer.GetByRole(AriaRole.Region, new() { Name = "Revisão de SKU" })).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("notification-center", ".omni-notification-center")]
    [InlineData("transfer-queue", ".omni-transfer-queue")]
    [InlineData("recurrence-editor", ".omni-recurrence-editor")]
    [InlineData("diff-viewer", ".omni-diff-viewer")]
    [InlineData("document-viewer", ".omni-document-viewer")]
    public async Task Showcase_ViewportEstreitoEAltoContraste_RenderizaComponente(string route, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(390, 844);
        await page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        await page.GotoAsync(fixture.BaseUrl + "/showcase/" + route);
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var components = page.Locator(selector);
        await Assertions.Expect(components.First).ToBeVisibleAsync();
        foreach (var component in await components.AllAsync())
        {
            await Assertions.Expect(component).ToBeVisibleAsync();
            Assert.True(await component.EvaluateAsync<bool>(
                "element => element.getBoundingClientRect().width <= window.innerWidth"));
        }
    }
}
