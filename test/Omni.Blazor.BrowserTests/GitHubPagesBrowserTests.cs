using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class GitHubPagesBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("/showcase/playground")]
    [InlineData("/showcase/playground/?source=direct#preview")]
    public async Task Navigate_PlaygroundDeepLink_LoadsAndRefreshesWithoutFallback(string path)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        var url = fixture.BaseUrl + path;
        Assert.Equal(200, (await page.GotoAsync(url))?.Status);
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Assertions.Expect(page.GetByTestId("catalog-playground")).ToBeVisibleAsync();
        // Firefox exposes the conditional response when the cached document is still current.
        var reload = await page.ReloadAsync();
        Assert.NotNull(reload);
        Assert.True(reload.Status is 200 or 304, $"Unexpected reload status {reload.Status}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Assertions.Expect(page.GetByTestId("catalog-playground")).ToBeVisibleAsync();
        Assert.EndsWith(path, page.Url);
    }

    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task Showcase_TituloERetornoAoTopo_PreservaConteudoENavegacao(int width)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, 900);
        await context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true });
        try
        {
            await page.GotoAsync($"{fixture.BaseUrl}/showcase/marketing");
            await BrowserFixture.WaitForNavigationFocusAsync(page);
            await Assertions.Expect(page.Locator(".omni-hero h1").First)
                .ToHaveTextAsync("Componentes Blazor feitos para você.");

            await page.GotoAsync($"{fixture.BaseUrl}/showcase/fab");
            await BrowserFixture.WaitForNavigationFocusAsync(page);
            var pane = page.Locator(".omni-showcase-body");
            var button = page.Locator(".omni-scroll-top-btn");
            await pane.HoverAsync();
            await page.Mouse.WheelAsync(0, 800);
            await Assertions.Expect(button).ToHaveAttributeAsync("tabindex", "0");
            Assert.True(await pane.EvaluateAsync<bool>("element => element.scrollTop > 300"));
            await button.ClickAsync();
            await Assertions.Expect(button).ToHaveAttributeAsync("tabindex", "-1");
            await page.WaitForFunctionAsync("document.querySelector('.omni-showcase-body').scrollTop === 0");
        }
        catch
        {
            string directory = Path.Combine("TestResults", "showcase", width.ToString());
            Directory.CreateDirectory(directory);
            await page.ScreenshotAsync(new() { Path = Path.Combine(directory, "failure.png") });
            await context.Tracing.StopAsync(new() { Path = Path.Combine(directory, "trace.zip") });
            throw;
        }
    }

    [Theory]
    [InlineData("quantity", "11", "1", "Escolha de 1 a 10 unidades.")]
    [InlineData("reference", "123456789", "ABC", "Use até 8 caracteres na referência.")]
    public async Task Validador_ValorInvalidoSeguidoDeCorrecao_RemoveMensagem(
        string field, string invalidValue, string validValue, string message)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/form-validation");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var form = page.Locator("form:has(input[name=cep])");
        var input = form.Locator($"input[name={field}]");
        var submit = form.GetByRole(AriaRole.Button, new() { Name = "Validar", Exact = true });
        var error = form.GetByText(message, new() { Exact = true });
        await input.FillAsync(invalidValue);
        await input.PressAsync("Tab");
        await submit.ClickAsync();
        await Assertions.Expect(error.First).ToBeVisibleAsync();

        await input.FillAsync(validValue);
        await input.PressAsync("Tab");
        await submit.ClickAsync();
        await Assertions.Expect(error).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Dialogo_Escape_DevolveFocoAntesDeRemoverModal(bool delayOverlay)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        var cancellationToken = TestContext.Current.CancellationToken;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (delayOverlay)
        {
            await page.RouteAsync("**/omni-overlay*.js*", async route =>
            {
                requested.TrySetResult();
                await release.Task.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
                await route.ContinueAsync();
            });
        }
        var opener = page.GetByRole(AriaRole.Button, new() { Name = "Confirmar simples", Exact = true });
        try
        {
            await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
            await BrowserFixture.WaitForNavigationFocusAsync(page);
            // Orca can move focus during activation, before Blazor opens the modal.
            await opener.EvaluateAsync("""
                button => button.addEventListener('click', () => {
                    document.querySelector('.omni-skip-link').focus();
                }, { once: true })
                """);
            await opener.FocusAsync();
            await opener.PressAsync("Enter");
        }
        finally
        {
            release.TrySetResult();
        }
        if (delayOverlay)
            await requested.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        var dialog = page.GetByRole(AriaRole.Dialog);
        await Assertions.Expect(dialog.GetByRole(AriaRole.Button, new() { Name = "Confirmar", Exact = true }))
            .ToBeFocusedAsync();
        await opener.EvaluateAsync("""
            button => button.addEventListener('focus', () => {
                window.dialogPresentAtFocusReturn = !!document.querySelector('[role=dialog]');
            }, { once: true })
            """);
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        await Assertions.Expect(opener).ToBeFocusedAsync();
        Assert.True(await page.EvaluateAsync<bool>("window.dialogPresentAtFocusReturn === true"));
    }
    [Fact]
    public async Task Confirm_dialog_is_activatable_in_the_published_WebAssembly()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.Console += (_, message) =>
        {
            if (message.Type == "error") errors.Add(message.Text);
        };
        page.PageError += (_, error) => errors.Add(error);

        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirmar simples", Exact = true })
            .ClickAsync();

        ILocator dialog = page.Locator(".omni-dialog");
        await dialog.WaitForAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Confirmar", Exact = true })
            .ClickAsync();
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Base_path_preserves_landing_navigation_and_deep_routes()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);

        IResponse? landingResponse = await page.GotoAsync($"{fixture.BaseUrl}/");
        Assert.NotNull(landingResponse);
        Assert.True(landingResponse.Ok, $"Landing returned HTTP {landingResponse.Status}.");

        int faviconStatus = await page.EvaluateAsync<int>(
            "async () => fetch(document.querySelector('link[rel=\"icon\"]')?.href ?? '').then(response => response.status)");
        Assert.Equal(200, faviconStatus);

        await page.GetByRole(AriaRole.Link, new() { Name = "Browse all components", Exact = true })
            .ClickAsync();
        await page.WaitForURLAsync($"{fixture.BaseUrl}/showcase");
        await page.GetByRole(AriaRole.Heading, new() { Name = "Omni.Blazor", Exact = true })
            .WaitForAsync();

        // Deep links must answer 200, not the 404 that a bare `404.html` fallback returns:
        // every client route is pre-rendered as its own .html by prepare_github_pages.py.
        IResponse? deepRouteResponse = await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        Assert.NotNull(deepRouteResponse);
        Assert.True(
            deepRouteResponse.Ok,
            $"Deep route returned HTTP {deepRouteResponse.Status}; it should be pre-rendered and answer 200.");
        await page.Locator("input[placeholder='Buscar pedidos']").First.WaitForAsync();

        // The demo's own stylesheet has to be linked by the host page, not just published.
        // Assert the effect, not the file: .omni-showcase-body owns `overflow:auto`, and the
        // library clips .omni-split-main, so losing it leaves the page content unreachable.
        string showcaseOverflow = await page.EvaluateAsync<string>(
            "() => getComputedStyle(document.querySelector('.omni-showcase-body')).overflowY");
        Assert.Equal("auto", showcaseOverflow);

        // An unknown route still has to fall back to the app shell, which boots and lets the
        // router render its own not-found page (the response status may legitimately be 404).
        IResponse? unknownRouteResponse = await page.GotoAsync($"{fixture.BaseUrl}/showcase/does-not-exist");
        Assert.NotNull(unknownRouteResponse);
        await page.GetByRole(AriaRole.Heading, new() { Name = "Page not found", Exact = true })
            .WaitForAsync();

        Assert.Empty(errors);
    }

    /// <summary>
    /// The agent-facing catalog ships with the site, so an agent can read it over HTTP with
    /// nothing installed. The Pages workflow copies these in, so this only holds against the
    /// prepared artifact — a plain host run has nothing to check, and says so rather than
    /// passing quietly. Nothing in the app links them; without this they can vanish unnoticed.
    /// </summary>
    [Fact]
    public async Task Agent_catalog_ships_with_the_prepared_site()
    {
        if (!fixture.ServesPreparedSite)
            Assert.Skip("Only the prepared GitHub Pages artifact carries the catalog files.");

        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();

        foreach (string asset in (string[])["llms.txt", "llms-full.txt", "components.json"])
        {
            IAPIResponse response = await page.APIRequest.GetAsync($"{fixture.BaseUrl}/{asset}");
            Assert.True(response.Ok, $"{asset} returned HTTP {response.Status}; it must ship with the site.");
        }
    }
}
