using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class JsModuleBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Feature_modules_are_loaded_lazily_and_shared_dependency_is_reused()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();

        await page.GotoAsync($"{fixture.BaseUrl}/test/js-modules");
        await page.GetByTestId("module-probe-status").WaitForAsync();

        string[] initialModules = await GetModuleResourcesAsync(page);
        Assert.Empty(initialModules);

        _ = await page.EvaluateAsync<bool>(
            """
            async () => {
                const moduleUrl = new URL('_content/Omni.Blazor/js/modules/omni-display.js', document.baseURI);
                const module = await import(moduleUrl.href);
                return module.invoke('parallax.supportsNative', []);
            }
            """);

        string[] displayModules = await GetModuleResourcesAsync(page);
        Assert.Equal(1, Count(displayModules, "omni-display.js"));
        Assert.Equal(1, Count(displayModules, "omni-module.js"));
        Assert.Equal(0, Count(displayModules, "omni-scroll.js"));

        _ = await page.EvaluateAsync<double>(
            """
            async () => {
                const moduleUrl = new URL('_content/Omni.Blazor/js/modules/omni-scroll.js', document.baseURI);
                const module = await import(moduleUrl.href);
                return module.invoke('scrollOffsetY', ['auto']);
            }
            """);

        string[] loadedModules = await GetModuleResourcesAsync(page);
        Assert.Equal(1, Count(loadedModules, "omni-display.js"));
        Assert.Equal(1, Count(loadedModules, "omni-scroll.js"));
        Assert.Equal(1, Count(loadedModules, "omni-module.js"));
        Assert.DoesNotContain(loadedModules, path => path.EndsWith("/js/Omni.js", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SubscribeViewport_AfterLastListenerLeft_ReportsReturnToPreviousWidth()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(1100, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/test/js-modules");
        await page.GetByTestId("module-probe-status").WaitForAsync();

        await using var probe = await page.EvaluateHandleAsync(
            """
            async () => {
                const url = new URL('_content/Omni.Blazor/js/modules/omni-responsive.js', document.baseURI);
                const { invoke } = await import(url.href);
                return {
                    subscribe(id) {
                        const receiver = {
                            async invokeMethodAsync(method, value) {
                                document.body.dataset.viewportEvent = id + '-' + value;
                            }
                        };
                        return invoke('subscribeViewport', [id, receiver, 'ChangedAsync']);
                    },
                    remove(id) { invoke('unsubscribeViewport', [id]); }
                };
            }
            """);
        Assert.Equal("lg", await probe.EvaluateAsync<string>("p => p.subscribe('first')"));
        await page.SetViewportSizeAsync(490, 800);
        await Assertions.Expect(page.Locator("body")).ToHaveAttributeAsync("data-viewport-event", "first-xs");
        await probe.EvaluateAsync("p => p.remove('first')");
        await page.SetViewportSizeAsync(1100, 800);
        Assert.Equal("lg", await probe.EvaluateAsync<string>("p => p.subscribe('next')"));
        await page.SetViewportSizeAsync(490, 800);
        await Assertions.Expect(page.Locator("body")).ToHaveAttributeAsync("data-viewport-event", "next-xs");
        await probe.EvaluateAsync("p => p.remove('next')");
    }

    private static Task<string[]> GetModuleResourcesAsync(IPage page)
        => page.EvaluateAsync<string[]>(
            """
            () => performance.getEntriesByType('resource')
                .map(entry => new URL(entry.name).pathname)
                .filter(path => path.includes('/_content/Omni.Blazor/js/modules/'))
            """);

    private static int Count(IEnumerable<string> paths, string fileName)
    {
        string stem = Path.GetFileNameWithoutExtension(fileName);
        return paths.Count(path =>
        {
            string loadedFileName = Path.GetFileName(path);
            return loadedFileName.Equals(fileName, StringComparison.Ordinal) ||
                   loadedFileName.StartsWith($"{stem}.", StringComparison.Ordinal) &&
                   loadedFileName.EndsWith(".js", StringComparison.Ordinal);
        });
    }
}
