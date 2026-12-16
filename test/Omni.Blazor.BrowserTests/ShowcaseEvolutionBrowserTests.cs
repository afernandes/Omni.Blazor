using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ShowcaseEvolutionBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("card", "<OmniCard>")]
    [InlineData("progress", "<OmniProgress")]
    [InlineData("alert", "NotificationSeverity.Warning")]
    public async Task Playground_ChangingPreview_UpdatesRazor(string route, string snippet)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var example = page.GetByTestId("display-playground");
        if (route == "alert")
            await example.Locator("select").SelectOptionAsync("Warning");
        else
            await example.Locator("input").PressAsync("ArrowRight");
        var code = example.GetByLabel("Código Razor");
        await Expect(code).ToHaveValueAsync(new System.Text.RegularExpressions.Regex(
            route == "alert" ? "Warning" : "66"));
        Assert.Contains(snippet, await code.InputValueAsync());
    }

    [Fact]
    public async Task Workflow_Export_SerializesCurrentNodes()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/workflow-designer");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var file = await page.RunAndWaitForDownloadAsync(() => page.GetByText("Baixar fluxo JSON").ClickAsync());
        Assert.Equal("fluxo.json", file.SuggestedFilename);
        using var json = System.Text.Json.JsonDocument.Parse(await File.ReadAllTextAsync((await file.PathAsync())!, TestContext.Current.CancellationToken));
        Assert.Contains("aprovar", json.RootElement.GetRawText());
    }

    [Fact]
    public async Task Theme_SaveLoadAndLegacyImport_RestoresOnlyValidTokens()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        var font = studio.GetByRole(AriaRole.Combobox, new() { Name = "Tipografia" });
        var json = studio.GetByLabel("JSON do tema");
        await font.ChooseAsync("Monoespaçada");
        await studio.GetByRole(AriaRole.Slider, new() { Name = "Sombra de" }).PressAsync("ArrowRight");
        await studio.GetByRole(AriaRole.Slider, new() { Name = "Transição de" }).PressAsync("ArrowRight");
        await studio.GetByText("Salvar neste navegador").ClickAsync();
        await Expect(studio.GetByText("Tema salvo neste navegador.")).ToBeVisibleAsync();
        var saved = await json.InputValueAsync();
        Assert.Contains("\"shadow\": 9", saved);
        Assert.Contains("\"motion\": 175", saved);
        await studio.GetByText("Restaurar padrão").ClickAsync();
        await Expect(font).ToContainTextAsync("Sistema");
        await studio.GetByText("Carregar tema salvo").ClickAsync();
        await Expect(json).ToHaveValueAsync(saved);
        await studio.GetByText("Remover tema salvo").ClickAsync();
        await Expect(studio.GetByText("Tema salvo removido.")).ToBeVisibleAsync();
        await studio.GetByText("Código e importação").ClickAsync();
        var input = studio.GetByLabel("Importar JSON");
        await input.FillAsync(saved.Replace("mono", "url(bad)"));
        await studio.GetByText("Aplicar JSON").ClickAsync();
        await Expect(studio.GetByText("JSON inválido.", new() { Exact = false })).ToBeVisibleAsync();
        await Expect(json).ToHaveValueAsync(saved);
        var legacy = System.Text.Json.Nodes.JsonNode.Parse(saved)!.AsObject();
        foreach (string key in new[] { "font", "shadow", "motion" }) legacy.Remove(key);
        await input.FillAsync(legacy.ToJsonString());
        await studio.GetByText("Aplicar JSON").ClickAsync();
        await Expect(font).ToContainTextAsync("Sistema");
    }
}
