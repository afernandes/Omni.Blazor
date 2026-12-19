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
        await studio.GetByRole(AriaRole.Combobox, new() { Name = "Tamanho do botão", Exact = true }).ChooseAsync("Lg");
        await studio.GetByRole(AriaRole.Combobox, new() { Name = "Estado do botão", Exact = true }).ChooseAsync("Carregando");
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
        await Assertions.Expect(studio.GetByText("Baixar CSS")).ToBeDisabledAsync();
        await Assertions.Expect(css).ToHaveValueAsync("");
        await studio.GetByText("Corrigir contraste").ClickAsync();
        await Assertions.Expect(studio.GetByText("Baixar CSS")).ToBeEnabledAsync();
        await Assertions.Expect(studio.Locator(".preview").Last.Locator("button")).Not.ToHaveCSSAsync("box-shadow", "none");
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
    [InlineData("metronic", "blue", "rgb(37, 99, 235)", "rgb(147, 197, 253)")]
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
        var label = preset == "ambar" ? "Âmbar" : char.ToUpperInvariant(preset[0]) + preset[1..];
        await panel.GetByRole(AriaRole.Combobox).ChooseAsync(label);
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
        await Assertions.Expect(panel.GetByRole(AriaRole.Combobox)).ToContainTextAsync(label);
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
        await studio.GetByRole(AriaRole.Combobox, new() { Name = "Cenário", Exact = true }).ChooseAsync("Aplicativo interativo");
        var frame = studio.FrameLocator("iframe");
        var metrics = frame.Locator(".metrics");
        await Assertions.Expect(metrics).ToBeVisibleAsync(new() { Timeout = 20000 });
        // The iframe has its own Blazor startup. Prerendered controls are visible before event binding.
        await page.WaitForFunctionAsync(
            "() => document.querySelector('.viewport iframe')?.contentWindow.__omniNavigationFocusLanded === true");
        Assert.Equal(360, await metrics.EvaluateAsync<int>("e => window.innerWidth"));
        await frame.GetByText("Revisar").ClickAsync();
        await Assertions.Expect(frame.GetByRole(AriaRole.Alert)).ToContainTextAsync("Informe o cliente");
        await frame.GetByLabel("Cliente", new() { Exact = true }).FillAsync("Teste");
        await frame.GetByText("Adicionar item").ClickAsync();
        await frame.GetByText("Revisar").ClickAsync();
        await Assertions.Expect(frame.GetByText("Revisar pedido")).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await studio.GetByRole(AriaRole.Combobox, new() { Name = "Prévia" }).ChooseAsync("Tablet · 768 px");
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
        // The responsive drawer releases its column after the viewport callback.
        await page.WaitForFunctionAsync("() => document.querySelector('.studio')?.clientWidth >= 240");
        await studio.GetByText("Visualizar", new() { Exact = true }).PressAsync("Enter");
        var proposal = studio.Locator(".preview").Last;
        await Assertions.Expect(proposal).ToBeVisibleAsync();
        Assert.True(await proposal.EvaluateAsync<bool>(
            "e => getComputedStyle(e).transitionDuration.split(',').every(t => parseFloat(t) <= 0.00001)"));
        Assert.True(await studio.EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth + 1"));
        await studio.GetByText("Editar", new() { Exact = true }).PressAsync("Space");
        await Assertions.Expect(proposal).ToBeHiddenAsync();
    }

    [Fact]
    public async Task LayoutBuilder_ConfigureDownloadAndReset_ReflectsEffectiveOptions()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        var drawer = shell.Locator(".omni-drawer");
        await Assertions.Expect(drawer).ToHaveCSSAsync("width", "280px");
        var audit = await shell.RunAxe();
        Assert.True(audit.Violations is null || !audit.Violations.Any(),
            string.Join(Environment.NewLine, audit.Violations?.Select(v => v.Id + " " +
                string.Join(", ", v.Nodes.Select(n => n.Html))) ?? []));
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await Assertions.Expect(drawer).ToHaveCSSAsync("transition-duration", "0.3s");
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Assertions.Expect(shell.GetByText("Azul de referência")).ToHaveCountAsync(0);
        await shell.GetByLabel("Menu estreito").CheckAsync();
        await Assertions.Expect(drawer).ToHaveCSSAsync("width", "224px");
        await shell.GetByLabel("Alternar menu").ClickAsync();
        await Assertions.Expect(drawer).ToHaveCSSAsync("width", "64px");
        await shell.GetByLabel("Direita para esquerda").CheckAsync();
        await shell.GetByLabel("Rodapé").UncheckAsync();
        await Assertions.Expect(shell).ToHaveAttributeAsync("dir", "rtl");
        await Assertions.Expect(shell.Locator("footer")).ToHaveCountAsync(0);
        var download = await page.RunAndWaitForDownloadAsync(() => shell.GetByText("Baixar layout Razor").ClickAsync());
        Assert.Equal("AppLayout.razor", download.SuggestedFilename);
        var code = await File.ReadAllTextAsync((await download.PathAsync())!, TestContext.Current.CancellationToken);
        Assert.DoesNotContain("data-mode", code);
        Assert.DoesNotContain("data-ink", code);
        Assert.Contains("        <ChildContent>", code);
        Assert.DoesNotContain("data-skin", code);
        Assert.Contains("compact", code);
        Assert.Contains("Open=\"false\"", code);
        Assert.DoesNotContain("<footer", code);
        await shell.GetByText("Restaurar layout").ClickAsync();
        await Assertions.Expect(shell).ToHaveAttributeAsync("data-profile", "standard");
        await shell.GetByRole(AriaRole.Button, new() { Name = "Vendas" }).ClickAsync();
        await Assertions.Expect(shell.Locator(".featured")).ToContainTextAsync("Pedidos entregues");
        await Assertions.Expect(shell).ToHaveAttributeAsync("dir", "ltr");
        await Assertions.Expect(drawer).ToHaveCSSAsync("width", "280px");
        await page.SetViewportSizeAsync(360, 800);
        await Assertions.Expect(drawer).ToHaveCSSAsync("width", "58px");
        Assert.True(await shell.Locator(".omni-main").EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth + 1"));
    }

    [Fact]
    public async Task Gallery_DamagedStorage_DoesNotOverwriteRevisions()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        const string key = "omni.preferences.v1.themes.gallery.v1";
        await page.EvaluateAsync("k => localStorage.setItem(k, 'broken')", key);
        await studio.GetByText("Galeria local").ClickAsync();
        await studio.GetByText("Recarregar galeria").ClickAsync();
        await Assertions.Expect(studio.GetByText("Galeria inválida.", new() { Exact = false })).ToBeVisibleAsync();
        await studio.GetByLabel("Nome do tema").FillAsync("Teste");
        await studio.GetByText("Criar tema").ClickAsync();
        Assert.Equal("broken", await page.EvaluateAsync<string>("k => localStorage.getItem(k)", key));
    }

    [Fact]
    public async Task Studio_MetronicAndWireframes_KeepAppearanceIndependent()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        await studio.GetByRole(AriaRole.Combobox, new() { Name = "Tema da aplicação", Exact = true }).ChooseAsync("Metronic");
        await studio.GetByText("Editar paleta Metronic 9.6").ClickAsync();
        await Assertions.Expect(studio.GetByLabel("Valor exato · Accent")).ToHaveValueAsync("#2563eb");
        await page.WaitForFunctionAsync("() => localStorage.getItem('omni.theme')?.endsWith('|metronic')");
        await studio.GetByRole(AriaRole.Link, new() { Name = "Layout Builder" }).ClickAsync();
        var shell = page.GetByTestId("layout-builder");
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-preset", "metronic");
        await Assertions.Expect(shell.GetByText("Baixar layout Razor")).ToHaveCSSAsync("background-color", "rgb(37, 99, 235)");
        await Assertions.Expect(shell.Locator("select")).ToHaveCountAsync(0);
        var selector = shell.GetByRole(AriaRole.Combobox, new() { Name = "Wireframe" });
        await selector.ChooseAsync("Só cabeçalho");
        await Assertions.Expect(shell.Locator(".omni-drawer")).ToHaveCountAsync(0);
        await shell.GetByText("Integração no aplicativo").ClickAsync();
        Assert.DoesNotContain("OmniDrawer", await shell.GetByLabel("Código do layout").InputValueAsync());
        await selector.ChooseAsync("Menu lateral compacto");
        await Assertions.Expect(shell.Locator(".omni-drawer")).ToHaveCSSAsync("width", "80px");
        await shell.GetByText("Prebuilts", new() { Exact = false }).ClickAsync();
        await Assertions.Expect(shell.GetByLabel("Exemplos funcionais").Locator("a")).ToHaveCountAsync(4);
        await shell.GetByText("Todos os wireframes").ClickAsync();
        await page.GetByText("Configurar barra de ações no Layout Builder").ClickAsync();
        await Assertions.Expect(shell.Locator(".atlas-tools")).ToHaveCountAsync(1);
        await Assertions.Expect(shell.Locator(".omni-drawer")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("html")).ToHaveAttributeAsync("data-preset", "metronic");
    }

    [Fact]
    public async Task Studio_AutomaticAndManualPalettes_PreserveOverrides()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        var mode = studio.GetByRole(AriaRole.Combobox, new() { Name = "Paleta da proposta", Exact = true });
        await mode.ChooseAsync("Automática · escura");
        var seed = studio.GetByLabel("Valor exato · Accent");
        await seed.FillAsync("#ffff00");
        await seed.PressAsync("Tab");
        await Assertions.Expect(studio.GetByLabel("Valor exato · Foreground")).ToHaveValueAsync("#000000");
        await Assertions.Expect(studio.Locator("output")).Not.ToContainTextAsync("abaixo de AA");
        var surface = studio.GetByLabel("Valor exato · Surface");
        await surface.FillAsync("#333333");
        await surface.PressAsync("Tab");
        await Assertions.Expect(mode).ToContainTextAsync("Manual");
        await seed.FillAsync("#00ffaa");
        await seed.PressAsync("Tab");
        await Assertions.Expect(surface).ToHaveValueAsync("#333333");
        await studio.GetByRole(AriaRole.Combobox, new() { Name = "Tema da aplicação", Exact = true }).ChooseAsync("Jade");
        await page.WaitForFunctionAsync("() => localStorage.getItem('omni.theme')?.endsWith('|jade')");
        await studio.GetByRole(AriaRole.Link, new() { Name = "Layout Builder" }).ClickAsync();
        await Assertions.Expect(page.GetByText("Baixar layout Razor")).ToHaveCSSAsync("background-color", "rgb(0, 103, 72)");
    }

    [Fact]
    public async Task Signals_ChangeUndoAndReset_PreservesExport()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        var success = studio.Locator("#pick-_success");
        await success.ClickAsync();
        var hex = studio.Locator(".omni-colorpicker-hexfield");
        await hex.FillAsync("#ffffff");
        await hex.PressAsync("Tab");
        await studio.GetByText("Escolha as cores de referência", new() { Exact = false }).ClickAsync();
        await Assertions.Expect(studio.GetByLabel("JSON do tema")).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("success"));
        await studio.GetByText("Versão anterior").ClickAsync();
        await Assertions.Expect(success).ToContainTextAsync("#047857");
        await studio.GetByText("Próxima versão").ClickAsync();
        await Assertions.Expect(success).ToContainTextAsync("#ffffff", new() { IgnoreCase = true });
        await studio.GetByText("Restaurar estados").ClickAsync();
        await Assertions.Expect(success).ToContainTextAsync("#047857");
    }
    [Fact]
    public async Task Wireframes_SelectStructure_UpdatesExport()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        var select = shell.GetByRole(AriaRole.Combobox, new() { Name = "Wireframe" });
        await select.ClickAsync();
        await Assertions.Expect(shell.GetByRole(AriaRole.Option)).ToHaveCountAsync(12);
        await select.PressAsync("Escape");
        await select.ChooseAsync("Quiosque");
        await Assertions.Expect(shell.Locator("header")).ToHaveCountAsync(0);
        await shell.GetByText("Integração no aplicativo").ClickAsync();
        var code = shell.GetByLabel("Código do layout");
        Assert.DoesNotContain("<header", await code.InputValueAsync());
        await select.ChooseAsync("Menu persistente");
        await Assertions.Expect(shell.Locator(".omni-drawer")).ToHaveAttributeAsync("data-variant", "persistent");
        Assert.Contains("DrawerVariant.Persistent", await code.InputValueAsync());
        await select.ChooseAsync("Barras superior e inferior");
        await shell.Locator(".atlas-bottom").GetByText("Clientes").ClickAsync();
        await Assertions.Expect(shell.Locator("h1")).ToHaveTextAsync("Clientes");
        Assert.Contains("atlas-bottom", await code.InputValueAsync());
        Assert.DoesNotContain("<footer", await code.InputValueAsync());
    }
    [Fact]
    public async Task Navigation_HybridAndInspector_FollowsSection()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        await shell.GetByRole(AriaRole.Combobox, new() { Name = "Wireframe" }).ChooseAsync("Híbrido");
        await shell.GetByLabel("Painel auxiliar").CheckAsync();
        await shell.Locator(".atlas-links").GetByText("Vendas").ClickAsync();
        await Assertions.Expect(shell.Locator("aside summary")).ToHaveTextAsync("Resumo de Vendas");
        await page.SetViewportSizeAsync(390, 844);
        await Assertions.Expect(shell.Locator(".omni-drawer")).ToHaveAttributeAsync("data-mobile", "1");
        await Assertions.Expect(shell.Locator(".omni-drawer")).Not.ToHaveAttributeAsync("data-open", "1");
    }
    [Fact]
    public async Task Catalog_FilterAndRead_UsesEmbeddedTemplates()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/prebuilts");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var models = page.Locator(".models > div");
        await Assertions.Expect(models).ToHaveCountAsync(26);
        await Assertions.Expect(page.GetByLabel("Compor aplicativo").Locator("a")).ToHaveCountAsync(5);
        await page.GetByRole(AriaRole.Combobox, new() { Name = "Categoria" }).ChooseAsync("Autenticação");
        await Assertions.Expect(models).ToHaveCountAsync(9);
        await page.GetByLabel("Buscar modelo").FillAsync("Login");
        await Assertions.Expect(models).ToHaveCountAsync(1);
        await models.Locator("button").ClickAsync();
        Assert.Contains("/templates/auth/login", await page.GetByLabel("Código Razor").InputValueAsync());
    }
    [Fact]
    public async Task Account_DemoSession_ValidatesAndEditsProfile()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder?prebuilt=account");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        await shell.GetByText("Acessar conta de teste").ClickAsync();
        await Assertions.Expect(shell.Locator("output")).ToHaveTextAsync("Confira os dados de teste.");
        await shell.GetByLabel("Código de teste").FillAsync("246810");
        await shell.GetByText("Acessar conta de teste").ClickAsync();
        await shell.GetByLabel("Nome de exibição").FillAsync("Lia");
        await shell.GetByText("Salvar perfil").ClickAsync();
        await Assertions.Expect(shell.GetByText("Olá, Lia")).ToBeVisibleAsync();
        await shell.GetByText("Sair da conta").ClickAsync();
        await Assertions.Expect(shell.GetByLabel("Código de teste")).ToHaveValueAsync("");
    }
    [Fact]
    public async Task Users_ChangeRoles_ProtectsLastAdmin()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder?prebuilt=users");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        var first = shell.Locator("article").Filter(new() { HasText = "Ana Costa" });
        await Assertions.Expect(first.GetByText("Suspender")).ToBeDisabledAsync();
        await shell.GetByLabel("Buscar pessoa").FillAsync("Bia");
        await Assertions.Expect(shell.Locator("article")).ToHaveCountAsync(1);
        await shell.GetByText("Tornar administrador").ClickAsync();
        await shell.GetByLabel("Buscar pessoa").FillAsync("");
        await first.GetByText("Suspender").ClickAsync();
        await Assertions.Expect(first.GetByText("Reativar")).ToBeEnabledAsync();
        await Assertions.Expect(shell.GetByText("Remover acesso administrativo")).ToBeDisabledAsync();
    }
    [Fact]
    public async Task Dashboard_Period_RecalculatesChartAndTotals()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder?prebuilt=metrics");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        await Assertions.Expect(shell.GetByText("220 pedidos")).ToBeVisibleAsync();
        await shell.GetByRole(AriaRole.Combobox, new() { Name = "Período dos pedidos", Exact = true }).ChooseAsync("Últimos 14 dias");
        await Assertions.Expect(shell.GetByRole(AriaRole.Meter)).ToHaveCountAsync(14);
        await Assertions.Expect(shell.GetByText("430 pedidos")).ToBeVisibleAsync();
    }
    [Fact]
    public async Task Sales_InsufficientInventory_PreventsOversellingAndSeparatesCustomers()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder?prebuilt=sales");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        var quantity = shell.GetByLabel("Quantidade");
        var sell = shell.GetByText("Registrar venda");
        await quantity.FillAsync("9");
        await quantity.PressAsync("Tab");
        await Assertions.Expect(sell).ToBeDisabledAsync();
        await shell.GetByText("Repor 5 unidades").ClickAsync();
        await sell.ClickAsync();
        await Assertions.Expect(shell.GetByText("Disponível · 4 unidades")).ToBeVisibleAsync();
        await Assertions.Expect(shell.Locator("output")).ToContainTextAsync("76,50");
        await shell.GetByRole(AriaRole.Combobox, new() { Name = "Cliente da venda", Exact = true }).ChooseAsync("Bruno");
        await Assertions.Expect(shell.Locator("output")).ToContainTextAsync("0 vendas");
    }
    [Fact]
    public async Task Planner_Postpone_MovesTaskAndReopensIt()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder?prebuilt=planner");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        var date = shell.GetByLabel("Data da agenda");
        await date.FillAsync("2026-12-15");
        await date.PressAsync("Tab");
        await shell.GetByLabel("Nova tarefa").FillAsync("Revisar estoque");
        await shell.GetByText("Agendar tarefa").ClickAsync();
        await shell.GetByLabel("Concluir Revisar estoque").CheckAsync();
        await Assertions.Expect(shell.Locator("output")).ToContainTextAsync("1 de 1");
        await shell.GetByText("Adiar um dia").ClickAsync();
        await Assertions.Expect(shell.Locator("output")).ToContainTextAsync("0 de 0");
        await shell.GetByText("16/12 · 1").ClickAsync();
        await Assertions.Expect(shell.GetByLabel("Concluir Revisar estoque")).Not.ToBeCheckedAsync();
    }
    [Fact]
    public async Task Application_ExportFiveScreens_IncludesSourcesAndRoutes()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder?prebuilt=metrics");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        await shell.GetByLabel("Incluir as cinco telas").CheckAsync();
        await shell.GetByLabel("Navegação superior").CheckAsync();
        var links = shell.Locator(".atlas-top .atlas-links button");
        await Assertions.Expect(links).ToHaveCountAsync(5);
        foreach (var link in await links.AllAsync())
            Assert.True(await link.EvaluateAsync<bool>("el => el.scrollWidth <= el.clientWidth && el.scrollHeight <= el.clientHeight"));
        await shell.Locator(".omni-drawer").GetByText("Agenda de tarefas").ClickAsync();
        await Assertions.Expect(shell.GetByLabel("Data da agenda")).ToBeVisibleAsync();
        await shell.Locator(".omni-drawer").GetByText("Indicadores de pedidos").ClickAsync();
        var download = await page.RunAndWaitForDownloadAsync(() => shell.GetByText("Baixar aplicativo ZIP").ClickAsync());
        using var zip = System.IO.Compression.ZipFile.OpenRead((await download.PathAsync())!);
        Assert.NotNull(zip.GetEntry("Starter.csproj"));
        Assert.NotNull(zip.GetEntry("PrebuiltFrame.razor.css"));
        Assert.NotNull(zip.GetEntry("SalesScreen.razor.cs"));
        foreach (var entry in zip.Entries.Where(file => file.Name.EndsWith("Screen.razor", StringComparison.Ordinal)))
        {
            using var source = new StreamReader(entry.Open());
            var markup = await source.ReadToEndAsync(TestContext.Current.CancellationToken);
            Assert.Contains("<Omni", markup);
            Assert.DoesNotMatch(@"<(?:input|button|textarea|select|meter|progress)\b", markup);
        }
        Assert.Equal(5, zip.Entries.Count(entry => entry.Name.StartsWith("Page_", StringComparison.Ordinal)));
        using var reader = new StreamReader(zip.GetEntry("AppLayout.razor")!.Open());
        Assert.Contains("href='planner'", await reader.ReadToEndAsync(TestContext.Current.CancellationToken));
    }
    [Fact]
    public async Task Prebuilts_MobileAndKeyboard_ChecksAccessibilityAndWidth()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        await page.SetViewportSizeAsync(390, 844);
        foreach (var id in new[] { "metrics", "sales", "users", "planner", "account" })
        {
            var title = id switch
            {
                "metrics" => "Indicadores de pedidos",
                "sales" => "Estoque, vendas e CRM",
                "users" => "Administração de usuários",
                "planner" => "Agenda de tarefas",
                _ => "Acesso e perfil"
            };
            await shell.GetByRole(AriaRole.Combobox, new() { Name = "Tela do aplicativo" }).ChooseAsync(title);
            await Assertions.Expect(shell.Locator(".workspace h2")).ToHaveTextAsync(title);
            await shell.GetByText("Ver aplicativo").ClickAsync();
            await Assertions.Expect(shell.Locator(".settings")).ToHaveCountAsync(0);
            var workspace = shell.Locator(".workspace");
            await workspace.Locator("input,select,button").First.FocusAsync();
            await page.Keyboard.PressAsync("Shift+Tab");
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(workspace.Locator("input,select,button").First).ToBeFocusedAsync();
            var audit = await workspace.RunAxe();
            Assert.True(audit.Violations is null || !audit.Violations.Any(),
                id + " " + string.Join(Environment.NewLine, audit.Violations?.Select(v => v.Id + " " +
                    string.Join(", ", v.Nodes.Select(n => n.Html))) ?? []));
            await shell.GetByRole(AriaRole.Button, new() { Name = "Layout Builder" }).ClickAsync();
        }
    }
    [Fact]
    public async Task Application_SavedBrand_UsesValidatedProposalAndCanRevert()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        await studio.GetByText("Salvar neste navegador").ClickAsync();
        await page.WaitForFunctionAsync("() => !!localStorage.getItem('omni.theme.studio.v1')");
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder?prebuilt=sales");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        await shell.GetByText("Usar proposta local salva").ClickAsync();
        await Assertions.Expect(page.Locator(".atlas-brand-theme")).ToHaveCountAsync(1);
        var download = await page.RunAndWaitForDownloadAsync(() => shell.GetByText("Baixar aplicativo ZIP").ClickAsync());
        using var zip = System.IO.Compression.ZipFile.OpenRead((await download.PathAsync())!);
        Assert.NotNull(zip.GetEntry("wwwroot/brand.css"));
        Assert.NotNull(zip.GetEntry("theme.json"));
        Assert.Null(zip.GetEntry("PlannerScreen.razor"));
        await shell.GetByText("Voltar ao tema global").ClickAsync();
        await Assertions.Expect(page.Locator(".atlas-brand-theme")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task LayoutBuilder_Keyboard_SelectsWireframeAndUpdatesMenu()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/layout-builder");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var shell = page.GetByTestId("layout-builder");
        var wireframe = shell.GetByRole(AriaRole.Combobox, new() { Name = "Wireframe" });
        await Assertions.Expect(shell.Locator(".omni-select-trigger")).ToHaveCountAsync(4);
        await wireframe.PressAsync("Enter");
        await Assertions.Expect(wireframe).ToHaveAttributeAsync("aria-expanded", "true");
        await wireframe.PressAsync("ArrowDown");
        await wireframe.PressAsync("Enter");
        await Assertions.Expect(wireframe).ToContainTextAsync("Menu persistente");
        await Assertions.Expect(shell.Locator(".omni-drawer")).ToHaveAttributeAsync("data-variant", "persistent");
    }
}
