using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class NavigationRegressionBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Resize_ResponsiveDrawerNV01_ClosesOnMobileAndReturnsToDesktop()
    {
        await using var context = await fixture.CreateContextAsync(width: 1366, height: 850);
        var page = await OpenAsync(context, "wireframes/drawer-variants");
        var group = page.GetByRole(AriaRole.Group, new() { Name = "Variante do Drawer" });
        await group.GetByRole(AriaRole.Button, new() { Name = "Responsive", Exact = true }).ClickAsync();
        var drawer = page.Locator("aside[data-variant=responsive]");
        await Expect(drawer).ToBeVisibleAsync();
        await page.SetViewportSizeAsync(390, 800);
        await Expect(drawer).ToHaveAttributeAsync("data-mobile", "1");
        await Expect(drawer).ToHaveAttributeAsync("inert", "");
        await page.Locator(".omni-drawer-toggle").First.ClickAsync();
        await Expect(drawer).ToHaveAttributeAsync("aria-modal", "true");
        await page.Keyboard.PressAsync("Escape");
        await Expect(drawer).ToHaveAttributeAsync("inert", "");
        await page.SetViewportSizeAsync(1366, 850);
        await Expect(drawer).ToHaveAttributeAsync("data-open", "1");
        await Expect(drawer).Not.ToHaveAttributeAsync("aria-modal", "true");
    }

    [Theory]
    [InlineData("ltr", "ArrowRight", "ArrowLeft")]
    [InlineData("rtl", "ArrowLeft", "ArrowRight")]
    public async Task Navigate_InlineBranchNV02_RespectsDirectionAndReturnsToParent(string dir, string forward, string back)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "panel-menu");
        var menu = page.Locator("nav.omni-panel-menu[aria-label=Cadastros]").First;
        await menu.EvaluateAsync("(el, dir) => el.dir = dir", dir);
        var toggle = menu.GetByRole(AriaRole.Button, new() { Name = "Cadastros" });
        await toggle.PressAsync(forward);
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await toggle.PressAsync(forward);
        await Expect(menu.GetByRole(AriaRole.Link).First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("End");
        await Expect(menu.GetByRole(AriaRole.Link).Last).ToBeFocusedAsync();
        await page.Keyboard.PressAsync(back);
        await Expect(toggle).ToBeFocusedAsync();
        await toggle.PressAsync(back);
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Fact]
    public async Task Navigate_TabWorkspaceNV03_RetainsInputAndClosesSelectedOrder()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "tabs");
        var scope = page.GetByTestId("tabs-workspace");
        var bar = scope.GetByRole(AriaRole.Tablist);
        await bar.EvaluateAsync("el => { el.dir = 'rtl'; el.style.width = '180px'; }");
        var tabs = scope.GetByRole(AriaRole.Tab);
        var note = scope.Locator("#note-101");
        await note.FillAsync("Portaria");
        await tabs.First.PressAsync("ArrowLeft");
        await Expect(tabs.Nth(1)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
        await Expect(scope.Locator("#note-102")).ToBeVisibleAsync();
        await scope.GetByRole(AriaRole.Button, new() { Name = "Fechar aba" }).ClickAsync();
        await Expect(scope.Locator("#note-103")).ToBeVisibleAsync();
        await tabs.First.ClickAsync();
        await Expect(note).ToHaveValueAsync("Portaria");
        await scope.GetByRole(AriaRole.Button, new() { Name = "Novo pedido" }).ClickAsync();
        await Expect(scope.Locator("#note-104")).ToBeVisibleAsync();
        await Expect(tabs.Last).ToBeInViewportAsync(new() { Ratio = 0.95f });
        await Expect(scope.Locator("[role=tab][tabindex='0']")).ToHaveCountAsync(1);
        Assert.True(await bar.EvaluateAsync<bool>("el => el.scrollWidth > el.clientWidth && getComputedStyle(el).overflowX === 'auto'"));
    }

    [Fact]
    public async Task Navigate_BreadcrumbHistoryNV04_RestoresCurrentPage()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "breadcrumb");
        var current = page.Locator(".omni-breadcrumb [aria-current=page]").First;
        await Expect(current).ToBeVisibleAsync();
        const string name = "Editar — Marina Costa";
        await Expect(current).ToHaveTextAsync(name);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tabs");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GoBackAsync();
        await Expect(current).ToHaveTextAsync(name);
        await page.GoForwardAsync();
        await Expect(page.GetByTestId("tabs-workspace")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(390)]
    [InlineData(1280)]
    public async Task Navigate_GuardedStepsNV05_RejectsInvalidAndAcceptsValidReference(int width)
    {
        await using var context = await fixture.CreateContextAsync(width: width, height: 850);
        var page = await OpenAsync(context, "stepper");
        var steps = page.GetByTestId("guarded-steps");
        var next = steps.Locator(".omni-stepper-foot button").Last;
        await next.ClickAsync();
        await Expect(steps.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
        await steps.Locator("#step-reference").FillAsync("ABC-123");
        await next.ClickAsync();
        await Expect(steps.Locator(".omni-stepper-body")).ToContainTextAsync("ABC-123");
        await steps.Locator(".omni-stepper-foot button").First.ClickAsync();
        await Expect(steps.Locator("#step-reference")).ToHaveValueAsync("ABC-123");
    }

    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }
}
