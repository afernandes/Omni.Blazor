using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class AuditRemediationBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Storage_BlockedWritesAndRemovals_ReportFailure()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        bool[] outcomes = await page.EvaluateAsync<bool[]>("""
            async () => {
                const {invoke} = await import(new URL('_content/Omni.Blazor/js/modules/omni-core.js', document.baseURI));
                const storage = window.localStorage;
                const key = 'audit-grid';
                const result = [invoke('storageSet', [key, 'demo']), invoke('storageRemove', [key])];
                const block = () => { throw new DOMException('Unavailable', 'QuotaExceededError'); };
                const {setItem, removeItem} = Storage.prototype;
                try {
                    Storage.prototype.setItem = Storage.prototype.removeItem = block;
                    return [...result, invoke('storageSet', [key, 'demo']), invoke('storageRemove', [key])];
                } finally {
                    Object.assign(Storage.prototype, {setItem, removeItem});
                    storage.removeItem(key);
                }
            }
            """);
        Assert.Equal([true, true, false, false], outcomes);
    }

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task PanelMenu_SuccessCount_MeetsTextContrast(string theme)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/citation");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
        var count = page.Locator(".omni-panel-menu-count.omni-meta-good:visible").First;
        await Assertions.Expect(count).ToBeVisibleAsync();
        foreach (var state in new[] { "default", "hover", "selected", "flyout" })
        {
            if (state == "hover") await count.HoverAsync();
            if (state == "selected")
                await count.EvaluateAsync("el => el.closest('.omni-panel-menu-item').classList.add('omni-active')");
            if (state == "flyout")
            {
                await page.GotoAsync($"{fixture.BaseUrl}/showcase/panel-menu");
                await BrowserFixture.WaitForNavigationFocusAsync(page);
                await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
                var trigger = page.Locator("[data-pm-trigger='1'][data-label='Pedidos']").First;
                await trigger.HoverAsync();
                count = trigger.Locator(".omni-panel-menu-flyout .omni-panel-menu-count.omni-meta-good").First;
            }
            await Assertions.Expect(count).ToBeVisibleAsync();
            var result = await count.RunAxe();
            Assert.DoesNotContain(result.Violations, violation => violation.Id == "color-contrast");
        }
    }

    [Fact]
    public async Task Splitter_KeyboardAndDrag_ExposeCurrentSize()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/splitter");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var splitter = page.Locator(".omni-splitter-horizontal").First;
        var bar = splitter.Locator("[role=separator][tabindex='0']").First;
        await bar.FocusAsync();
        var start = await bar.GetAttributeAsync("aria-valuenow");
        Assert.NotNull(start);
        await bar.PressAsync("ArrowRight");
        await Assertions.Expect(bar).Not.ToHaveAttributeAsync("aria-valuenow", start);
        var moved = await bar.GetAttributeAsync("aria-valuenow");
        await bar.EvaluateAsync("element => element.scrollIntoView({block: 'center', behavior: 'instant'})");
        await bar.HoverAsync();
        var box = (await bar.BoundingBoxAsync())!;
        await page.Mouse.DownAsync();
        await Assertions.Expect(splitter.Locator(".omni-splitter-bar-dragging")).ToBeVisibleAsync();
        await page.Mouse.MoveAsync(box.X + 30, box.Y + box.Height / 2, new() { Steps = 10 });
        await page.Mouse.UpAsync();
        await Assertions.Expect(bar).Not.ToHaveAttributeAsync("aria-valuenow", moved!);
        var result = await splitter.RunAxe();
        Assert.DoesNotContain(result.Violations, v => v.Id is "aria-required-attr" or "nested-interactive");
    }

    [Fact]
    public async Task Grid_ReloadAndReset_RestoresThenRemovesLatestView()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/audit-regressions");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("persistent-grid");
        await Assertions.Expect(grid).ToContainTextAsync("primeira");
        await page.GetByTestId("save-view").ClickAsync();
        await page.WaitForFunctionAsync("() => JSON.parse(localStorage.getItem('omni.grid.audit-view'))?.search === 'segunda'");
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Assertions.Expect(grid).ToContainTextAsync("segunda");
        await Assertions.Expect(grid).Not.ToContainTextAsync("primeira");
        await page.GetByTestId("reset-view").ClickAsync();
        await page.WaitForFunctionAsync("() => localStorage.getItem('omni.grid.audit-view') === null");
        await Assertions.Expect(grid).ToContainTextAsync("primeira");
    }

    [Fact]
    public async Task Upload_DefaultHost_DoesNotAdvertisePersistence()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        foreach (string route in new[] { "upload", "transfer-queue" })
        {
            await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
            await Assertions.Expect(page.GetByTestId("demo-upload-unavailable")).ToBeVisibleAsync();
        }
    }
}
