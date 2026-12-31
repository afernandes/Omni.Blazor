using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class NavigationDepthBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task TreeGrid_AlternatingEdges_PreservesCurrentWindowAndFocus()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "tree-grid");
        var tree = page.GetByTestId("virtual-tree");
        var first = tree.Locator("tr[aria-rowindex='2']");
        var last = tree.Locator("tr[aria-rowindex='5001']");
        await BrowserFixture.PositionControlAsync(first);
        for (var round = 0; round < 5; round++)
        {
            await first.PressAsync("End");
            await Expect(last).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("ArrowLeft");
            await Expect(tree.Locator("tr[aria-rowindex='4992']")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Home");
            await Expect(first).ToBeFocusedAsync();
        }
        await tree.Locator(".omni-tree-grid-scroller").EvaluateAsync("el => el.scrollTop = el.scrollHeight");
        await Expect(last).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("ltr", "ArrowRight", "ArrowLeft")]
    [InlineData("rtl", "ArrowLeft", "ArrowRight")]
    public async Task Submenu_LogicalArrows_TraversesTwoLevelsAndRestoresTrigger(string dir, string forward, string back)
    {
        await using var context = await fixture.CreateContextAsync(width: 390, height: 700);
        var page = await OpenAsync(context, "popover");
        var menu = page.GetByTestId("report-menu");
        await menu.EvaluateAsync("(el, dir) => el.dir = dir", dir);
        var trigger = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Exportar relatório" });
        await BrowserFixture.PositionControlAsync(trigger);
        await trigger.PressAsync(forward);
        var child = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Planilha", Exact = true });
        await Expect(child).ToBeFocusedAsync();
        await child.PressAsync(forward);
        var grandchild = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Planilha completa" });
        await Expect(grandchild).ToBeFocusedAsync();
        await Expect(grandchild).ToBeInViewportAsync(new() { Ratio = 0.95f });
        await page.Keyboard.PressAsync(back);
        await Expect(child).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(menu.Locator(":popover-open")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task ContextMenu_TouchThenKeyboard_ShowsLoadedCommandsAndReturns()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 390, height: 580);
        var page = await OpenAsync(context, "context-menu");
        await page.GetByTestId("transfer-branch").TapAsync();
        var menu = page.Locator(".omni-context-menu");
        await menu.GetByRole(AriaRole.Menuitem, new() { Name = "Filiais" }).TapAsync();
        await Expect(menu.GetByRole(AriaRole.Menuitem, new() { Name = "Filial 01" })).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("End");
        var last = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Filial 20" });
        await Expect(last).ToBeFocusedAsync();
        await page.EvaluateAsync("""
            () => {
                window.dispatchEvent(new Event('resize'));
                return new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(() => resolve(true))));
            }
            """);
        await Expect(last).ToBeInViewportAsync(new() { Ratio = 0.95f });
        await Expect(last).ToHaveAttributeAsync("tabindex", "0");
        await Expect(menu.Locator("[role=menuitem][tabindex='0']")).ToHaveCountAsync(1);
        await page.Keyboard.PressAsync("Escape");
        await Expect(menu.GetByRole(AriaRole.Menuitem, new() { Name = "Filiais" })).ToBeFocusedAsync();
    }

    [Fact]
    public async Task TabList_NarrowContainer_SelectsOffscreenTabAndReturnsFocus()
    {
        await using var context = await fixture.CreateContextAsync(width: 390, height: 700);
        var page = await OpenAsync(context, "tabs");
        var queue = page.GetByTestId("tab-queue");
        await queue.GetByRole(AriaRole.Button, new() { Name = "Listar atendimentos" }).ClickAsync();
        var items = queue.GetByRole(AriaRole.Menuitem);
        await Expect(items.First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(items.Nth(2)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");
        var selected = queue.GetByRole(AriaRole.Tab, new() { Name = "Entrega" });
        await Expect(selected).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(selected).ToBeFocusedAsync();
        await Expect(selected).ToBeInViewportAsync(new() { Ratio = 0.95f });
        await queue.GetByRole(AriaRole.Button, new() { Name = "Listar atendimentos" }).ClickAsync();
        await queue.GetByRole(AriaRole.Menuitem, new() { Name = "Fechar outras abas" }).ClickAsync();
        await Expect(queue.GetByRole(AriaRole.Tab)).ToHaveCountAsync(2);
        await Expect(selected).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Breadcrumb_ContainerResize_ExposesIntermediateLinksAndOneCurrentPage()
    {
        await using var context = await fixture.CreateContextAsync(width: 1366, height: 850);
        var page = await OpenAsync(context, "breadcrumb");
        var trail = page.GetByTestId("compact-trail");
        var names = await page.Locator("nav.omni-breadcrumb")
            .EvaluateAllAsync<string[]>("nodes => nodes.map(node => node.getAttribute('aria-label'))");
        Assert.DoesNotContain(names, string.IsNullOrWhiteSpace);
        Assert.Equal(names.Length, names.Distinct().Count());
        var trigger = trail.GetByRole(AriaRole.Button, new() { Name = "Níveis intermediários" });
        await Expect(trail.GetByRole(AriaRole.Link, new() { Name = "Menus" })).ToBeVisibleAsync();
        await trail.EvaluateAsync("el => el.style.width = '280px'");
        await Expect(trail.Locator("[aria-current=page]")).ToHaveCountAsync(1);
        await trigger.ClickAsync();
        var link = trail.GetByRole(AriaRole.Menuitem, new() { Name = "Menus" });
        await Expect(link).ToBeFocusedAsync();
        await link.PressAsync("Enter");
        await Expect(page.GetByTestId("operations")).ToBeVisibleAsync();
    }

    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }
}
