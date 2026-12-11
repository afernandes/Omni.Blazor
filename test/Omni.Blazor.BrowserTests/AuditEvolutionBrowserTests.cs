using System.Text;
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
        await Assertions.Expect(page.Locator(".omni-pivot tbody th[scope=row]").Filter(new() { HasTextString = "São Paulo" })).ToBeVisibleAsync();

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
        await input.FillAsync("Olá @An");
        await Assertions.Expect(page.Locator(".omni-mention-input [role=option]")).ToHaveCountAsync(1);
        await input.PressAsync("Enter");
        await Assertions.Expect(input).ToHaveValueAsync("Olá @Ana ");
        await Assertions.Expect(page.Locator("li").Filter(new() { HasTextString = "Ana — user-ana" })).ToHaveCountAsync(1);
        await input.FillAsync("Texto alterado");
        await Assertions.Expect(page.Locator("li").Filter(new() { HasTextString = "user-ana" })).ToHaveCountAsync(0);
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
