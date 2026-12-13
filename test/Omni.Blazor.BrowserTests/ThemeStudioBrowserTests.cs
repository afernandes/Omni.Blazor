using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ThemeStudioBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Import_InvalidThenValidJson_PreservesPreviewAndUpdatesContrast()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(360, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        await Assertions.Expect(studio.Locator(".palette[role=group][aria-label]")).ToHaveCountAsync(1);
        var input = studio.GetByLabel("Importar JSON");
        var json = studio.GetByLabel("JSON do tema");
        var css = studio.GetByLabel("CSS do tema");
        var initial = await json.InputValueAsync();
        await studio.GetByLabel("Tamanho do botão").SelectOptionAsync("Lg");
        await studio.GetByLabel("Estado do botão").SelectOptionAsync("loading");
        await Assertions.Expect(studio.Locator("button[aria-busy=true]")).ToHaveCountAsync(2);
        var markup = await studio.GetByLabel("Exemplo Razor").InputValueAsync();
        Assert.Contains("ComponentSize.Lg", markup);
        Assert.Contains("Loading=\"true\"", markup);
        var apply = studio.GetByRole(AriaRole.Button, new() { Name = "Aplicar JSON" });
        await input.FillAsync(initial.Replace("#115e59", "red;}a{"));
        await apply.ClickAsync();
        await Assertions.Expect(studio.GetByText("JSON inválido.", new() { Exact = false })).ToBeVisibleAsync();
        Assert.Equal(initial, await json.InputValueAsync());
        await input.FillAsync(initial.Replace("#115e59", "#ffffff"));
        await apply.ClickAsync();
        await Assertions.Expect(studio.Locator("output")).ToContainTextAsync("abaixo de AA");
        Assert.Contains("--omni-accent: #ffffff", await css.InputValueAsync());
        await studio.GetByRole(AriaRole.Button, new() { Name = "Restaurar padrão" }).ClickAsync();
        await Assertions.Expect(json).ToHaveValueAsync(initial);
        Assert.True(await studio.EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth + 1"));
    }
}
