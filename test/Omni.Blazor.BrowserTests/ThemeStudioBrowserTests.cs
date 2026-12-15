using Deque.AxeCore.Playwright;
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
        await studio.GetByText("Código e importação").ClickAsync();
        var input = studio.GetByLabel("Importar JSON");
        var json = studio.GetByLabel("JSON do tema");
        var css = studio.GetByLabel("CSS do tema");
        var initial = await json.InputValueAsync();
        await studio.GetByText("Visualizar", new() { Exact = true }).ClickAsync();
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

    [Fact]
    public async Task ThemePicker_SystemAfterCustomization_PreservesAccentAndDensityAcrossReload()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Light });
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.Locator(".omni-theme-picker-btn:visible").First;
        var panel = page.Locator(".omni-theme-picker-panel:visible").First;
        await trigger.ClickAsync();
        await Assertions.Expect(panel.Locator("[aria-pressed]")).ToHaveCountAsync(18);
        await panel.Locator("[title=blue]").ClickAsync();
        await Assertions.Expect(panel.Locator("[title=blue]")).ToHaveAttributeAsync("aria-pressed", "true");
        await Assertions.Expect(panel.Locator("[title=blue] span")).ToHaveCSSAsync("background-color", "rgb(37, 99, 235)");
        var choices = panel.Locator(".omni-theme-picker-mode-btn");
        await choices.Nth(3).ClickAsync();
        await choices.Nth(0).ClickAsync();
        await choices.Nth(2).ClickAsync();
        await page.WaitForFunctionAsync("() => localStorage.getItem('omni.theme')?.startsWith('blue|system|compact')");
        await page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });
        var root = page.Locator("html");
        await Assertions.Expect(root).ToHaveAttributeAsync("data-theme", "dark");
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Assertions.Expect(root).ToHaveAttributeAsync("data-accent", "blue");
        await Assertions.Expect(root).ToHaveAttributeAsync("data-density", "compact");
        await Assertions.Expect(root).ToHaveAttributeAsync("data-theme", "dark");
    }

    [Fact]
    public async Task Export_AdvancedTheme_MatchesProposalOutsideStudio()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        await studio.GetByText("Código e importação").ClickAsync();
        await studio.GetByLabel("Importar JSON").FillAsync("""
            {"accent":"#1847b9","foreground":"#ffffff","surface":"#f0fdfa","text":"#134e4a","radius":27,
             "gap":29,"font":"mono","shadow":21,"motion":225,"heading":36,"body":19,"border":3,"density":19,"timing":"linear"}
            """);
        await studio.GetByText("Aplicar JSON").ClickAsync();
        var proposal = studio.Locator(".preview").Last;
        await Assertions.Expect(proposal.Locator("strong")).ToHaveCSSAsync("font-size", "36px");
        await Assertions.Expect(proposal.Locator("button")).ToHaveCSSAsync("padding-top", "19px");
        var css = await studio.GetByLabel("CSS do tema").InputValueAsync();
        await page.AddStyleTagAsync(new() { Content = css });
        var styles = await proposal.EvaluateAsync<string[]>("""
            e => {
                const copy = e.cloneNode(true);
                copy.className = "brand";
                copy.removeAttribute("style");
                document.body.append(copy);
                const read = node => JSON.stringify([node, node.querySelector('strong'), node.querySelector('button')].map(el => {
                    const s = getComputedStyle(el);
                    return [s.fontSize, s.fontFamily, s.color, s.backgroundColor, s.borderWidth, s.borderRadius,
                        s.boxShadow, s.gap, el.tagName === 'BUTTON' ? s.paddingTop : ''];
                }));
                const result = [read(e), read(copy)];
                copy.remove();
                return result;
            }
            """);
        Assert.Equal(styles[0], styles[1]);
    }

    [Fact]
    public async Task Import_BlueOnWhite_UsesAccessibleHover()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        await studio.GetByText("Código e importação").ClickAsync();
        var json = await studio.GetByLabel("JSON do tema").InputValueAsync();
        await studio.GetByLabel("Importar JSON").FillAsync(json.Replace("#115e59", "#2563eb"));
        await studio.GetByText("Aplicar JSON").ClickAsync();
        var button = studio.Locator(".preview").Last.Locator("button");
        await Assertions.Expect(button).ToHaveCSSAsync("background-color", "rgb(37, 99, 235)");
        await button.HoverAsync();
        await Assertions.Expect(button).ToHaveCSSAsync("background-color", "rgb(31, 84, 200)");
        await Assertions.Expect(studio.Locator("output")).ToContainTextAsync("Ao passar o mouse");
        await Assertions.Expect(studio.Locator("output")).Not.ToContainTextAsync("abaixo de AA");
    }

    [Theory]
    [InlineData("grafite", "indigo", "rgb(73, 59, 176)", "rgb(187, 181, 255)")]
    [InlineData("farol", "blue", "rgb(0, 51, 153)", "rgb(255, 225, 92)")]
    [InlineData("jade", "emerald", "rgb(0, 103, 72)", "rgb(105, 225, 181)")]
    [InlineData("oceano", "blue", "rgb(24, 85, 180)", "rgb(145, 189, 255)")]
    [InlineData("ambar", "amber", "rgb(217, 119, 6)", "rgb(255, 184, 76)")]
    public async Task Preset_SelectAndReload_UsesCorrespondingSurfaces(string preset, string accent, string light, string dark)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Light });
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.Locator(".omni-theme-picker-btn:visible").First;
        await trigger.ClickAsync();
        var panel = page.Locator(".omni-theme-picker-panel:visible").First;
        await panel.Locator("select").SelectOptionAsync(preset);
        var button = page.GetByTestId("theme-studio").Locator(".preview button").First;
        await Assertions.Expect(button).ToHaveCSSAsync("background-color", light);
        await Assertions.Expect(panel.Locator($"[title='{accent}'] span")).ToHaveCSSAsync("background-color", light);
        await panel.Locator(".omni-theme-picker-mode-btn").Nth(1).ClickAsync();
        await Assertions.Expect(button).ToHaveCSSAsync("background-color", dark);
        await page.WaitForFunctionAsync("k => localStorage.getItem('omni.theme')?.endsWith('|1|comfortable|' + k)", preset);
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-preset", preset);
        await Assertions.Expect(button).ToHaveCSSAsync("background-color", dark);
        await trigger.ClickAsync();
        await Assertions.Expect(panel.Locator("select")).ToHaveValueAsync(preset);
    }
    [Fact]
    public async Task Edit_ExactColorAndReset_RestoresPreviousValue()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        var color = studio.GetByLabel("Valor exato · Accent");
        await color.FillAsync("#112233");
        await color.PressAsync("Tab");
        await Assertions.Expect(studio.GetByText("Alterações não salvas")).ToBeVisibleAsync();
        await studio.GetByLabel("Restaurar Cor principal").ClickAsync();
        await Assertions.Expect(color).ToHaveValueAsync("#115e59");
        await studio.GetByText("Versão anterior").ClickAsync();
        await Assertions.Expect(color).ToHaveValueAsync("#112233");
    }
    [Fact]
    public async Task Preview_DeviceSwitchAndCheckout_UsesIndependentViewport()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        await studio.GetByLabel("Cenário").SelectOptionAsync("app");
        var frame = studio.FrameLocator("iframe");
        var metrics = frame.Locator(".metrics");
        await Assertions.Expect(metrics).ToBeVisibleAsync(new() { Timeout = 20000 });
        Assert.Equal(360, await metrics.EvaluateAsync<int>("e => window.innerWidth"));
        await frame.GetByText("Revisar").ClickAsync();
        await Assertions.Expect(frame.GetByRole(AriaRole.Alert)).ToContainTextAsync("Informe o cliente");
        await frame.GetByLabel("Cliente", new() { Exact = true }).FillAsync("Teste");
        await frame.GetByText("Adicionar item").ClickAsync();
        await frame.GetByText("Revisar").ClickAsync();
        await Assertions.Expect(frame.GetByText("Revisar pedido")).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await studio.GetByRole(AriaRole.Combobox, new() { Name = "Prévia" }).SelectOptionAsync("768");
        await Assertions.Expect(studio.Locator("iframe")).ToHaveAttributeAsync("width", "768");
        await page.WaitForFunctionAsync("() => document.querySelector('.viewport iframe')?.contentWindow.innerWidth === 768");
        Assert.Equal(768, await metrics.EvaluateAsync<int>("e => window.innerWidth"));
    }
    [Fact]
    public async Task Gallery_DuplicateReloadRestoreAndDelete_PreservesOriginal()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        await studio.GetByText("Galeria local").ClickAsync();
        await studio.GetByLabel("Nome do tema").FillAsync("Teste");
        await studio.GetByText("Criar tema").ClickAsync();
        var color = studio.GetByLabel("Valor exato · Accent");
        await color.FillAsync("#112233");
        await color.PressAsync("Tab");
        await studio.GetByText("Salvar nova versão").ClickAsync();
        await studio.GetByText("Restaurar 1 atrás").WaitForAsync();
        await studio.GetByText("Duplicar").ClickAsync();
        await Assertions.Expect(studio.GetByText("Teste cópia 1")).ToBeVisibleAsync();
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await studio.GetByText("Galeria local").ClickAsync();
        await studio.GetByText("Abrir última").First.ClickAsync();
        await Assertions.Expect(color).ToHaveValueAsync("#112233");
        await studio.GetByText("Restaurar 1 atrás").ClickAsync();
        await Assertions.Expect(color).ToHaveValueAsync("#115e59");
        await studio.GetByText("Excluir").Last.ClickAsync();
        await studio.GetByText("Confirmar exclusão").ClickAsync();
        await Assertions.Expect(studio.Locator("article")).ToHaveCountAsync(1);
    }
    [Fact]
    public async Task Studio_KeyboardReducedMotionAndNarrowLayout_RemainsAccessible()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await studio.GetByText("Galeria local").ClickAsync();
        await studio.GetByText("Código e importação").ClickAsync();
        var result = await studio.RunAxe();
        Assert.True(result.Violations is null || !result.Violations.Any(),
            string.Join(Environment.NewLine, result.Violations?.Select(v => v.Id + " " +
                string.Join(", ", v.Nodes.Select(n => n.Html))) ?? []));
        await page.SetViewportSizeAsync(360, 800);
        await studio.GetByText("Visualizar", new() { Exact = true }).PressAsync("Enter");
        var proposal = studio.Locator(".preview").Last;
        await Assertions.Expect(proposal).ToBeVisibleAsync();
        Assert.True(await proposal.EvaluateAsync<bool>(
            "e => getComputedStyle(e).transitionDuration.split(',').every(t => parseFloat(t) <= 0.00001)"));
        Assert.True(await studio.EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth + 1"));
        await studio.GetByText("Editar", new() { Exact = true }).PressAsync("Space");
        await Assertions.Expect(proposal).ToBeHiddenAsync();
    }
}
