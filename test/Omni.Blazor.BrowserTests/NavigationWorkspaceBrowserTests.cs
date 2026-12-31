using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class NavigationWorkspaceBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Close_UnsavedQuote_RetainsInputUntilSaved()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "tabs");
        var queue = page.GetByTestId("tab-queue");
        var quote = queue.GetByRole(AriaRole.Tab, new() { Name = "Orçamento" });
        await quote.ClickAsync();
        await queue.Locator("#quote-note").FillAsync("Frágil");
        await quote.PressAsync("Delete");
        await Expect(page.GetByTestId("queue-status")).ToContainTextAsync("Salve");
        await Expect(queue.Locator("#quote-note")).ToHaveValueAsync("Frágil");
        await queue.GetByRole(AriaRole.Button, new() { Name = "Salvar" }).ClickAsync();
        await quote.Locator(".omni-tab-close").ClickAsync();
        await Expect(quote).ToHaveCountAsync(0);
        await Expect(queue.Locator("[aria-selected=true]")).ToHaveTextAsync("Entrega");
    }

    [Fact]
    public async Task Reorder_KeyboardAndDrag_PreservesPinnedBoundary()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "tabs");
        var queue = page.GetByTestId("tab-queue");
        var tabs = queue.GetByRole(AriaRole.Tab);
        await tabs.Nth(1).ClickAsync();
        await tabs.Nth(1).PressAsync("Control+Shift+ArrowRight");
        await Expect(tabs.Last).ToHaveTextAsync("Orçamento");
        await Expect(tabs.Last).ToHaveAttributeAsync("aria-selected", "true");
        await tabs.Last.DragToAsync(tabs.Nth(1));
        await Expect(tabs.Nth(1)).ToHaveTextAsync("Orçamento");
        await tabs.Nth(1).PressAsync("Control+Shift+ArrowLeft");
        await Expect(tabs.First).ToHaveTextAsync("Fila");
        await Expect(tabs.First.Locator(".omni-tab-close")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Search_Operations_RestoresManualExpansionAcrossReload()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "panel-menu");
        var menu = page.GetByTestId("operations");
        await Expect(page.Locator("main aside.omni-drawer.omni-drawer-collapsed").First)
            .ToHaveAttributeAsync("role", "presentation");
        var filter = page.Locator("#menu-filter");
        await Expect(menu.GetByText("Menu atual")).ToBeVisibleAsync();
        await filter.FillAsync("expedicao");
        await Expect(menu.GetByText("Expedição")).ToBeVisibleAsync();
        await Expect(menu.GetByText("Pedidos")).ToBeHiddenAsync();
        await filter.FillAsync("");
        await Expect(menu.GetByText("Expedição")).ToBeHiddenAsync();
        await menu.GetByText("Logística").ClickAsync();
        await Expect(menu.GetByText("Expedição")).ToBeVisibleAsync();
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(menu.GetByText("Expedição")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Resize_DesktopGrip_PersistsAndClampsWidth()
    {
        await using var context = await fixture.CreateContextAsync(width: 1366, height: 850);
        var page = await OpenAsync(context, "wireframes/drawer-variants");
        var grip = page.Locator(".omni-drawer-grip:not([hidden])");
        await Expect(grip).ToBeVisibleAsync();
        await grip.PressAsync("Home");
        await Expect(page.Locator("aside:has(.omni-drawer-grip)")).ToHaveCSSAsync("width", "180px");
        await grip.PressAsync("ArrowRight");
        await Expect(page.Locator("aside:has(.omni-drawer-grip)")).ToHaveCSSAsync("width", "190px");
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.Locator("aside:has(.omni-drawer-grip)")).ToHaveCSSAsync("width", "190px");
        await Expect(grip).ToHaveAttributeAsync("aria-valuenow", "190");
        var rect = (await grip.BoundingBoxAsync())!;
        await page.Mouse.MoveAsync(rect.X + 4, rect.Y + 20);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(rect.X + 80, rect.Y + 20);
        await Expect(grip).ToHaveAttributeAsync("aria-valuenow", "266");
        await page.Keyboard.PressAsync("Escape");
        await page.Mouse.UpAsync();
        await Expect(page.Locator("aside:has(.omni-drawer-grip)")).ToHaveCSSAsync("width", "190px");
        await page.Mouse.MoveAsync(rect.X + 4, rect.Y + 20);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(rect.X + 64, rect.Y + 20);
        await page.Mouse.UpAsync();
        await Expect(page.Locator("aside:has(.omni-drawer-grip)")).ToHaveCSSAsync("width", "250px");
        var variants = page.GetByRole(AriaRole.Group, new() { Name = "Variante do Drawer" });
        await variants.GetByRole(AriaRole.Button, new() { Name = "Responsive", Exact = true }).ClickAsync();
        await page.SetViewportSizeAsync(390, 800);
        await Expect(grip).ToHaveCountAsync(0);
        await page.SetViewportSizeAsync(1366, 850);
        await Expect(page.Locator("aside:has(.omni-drawer-grip)")).ToHaveCSSAsync("width", "250px");
    }

    [Fact]
    public async Task Skip_OptionalReview_DistinguishesSkippedFromCompleted()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "stepper");
        var steps = page.GetByTestId("step-skip");
        await steps.GetByRole(AriaRole.Button, new() { Name = "Pular conferência" }).ClickAsync();
        await Expect(steps.Locator(".omni-stepper-body")).ToContainTextAsync("Conferência pulada");
        await Expect(steps.Locator("li.omni-stepper-skipped")).ToHaveCountAsync(1);
    }

    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }
}
