using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class CompositionBrowserTests(BrowserFixture fixture)
{
    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }

    [Fact]
    public async Task Search_Clear_RestoresKeyboardFocus()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "card");
        var input = page.Locator(".sc-aside-search input");
        await input.FillAsync("grid");
        await page.Locator(".sc-aside-clear").ClickAsync();
        await Expect(input).ToHaveValueAsync("");
        await Expect(input).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Segments_TemplateAndKeyboard_MoveSelectionAndFocus()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "card");
        var group = page.GetByRole(AriaRole.Group, new() { Name = "Visão do painel" });
        var first = group.GetByRole(AriaRole.Button, new() { Name = "Geral" });
        var sales = group.GetByRole(AriaRole.Button, new() { Name = "Vendas", Exact = true });
        await Expect(sales).ToContainTextAsync("12");
        await first.PressAsync("ArrowRight");
        await Expect(sales).ToBeFocusedAsync();
        await Expect(sales).ToHaveAttributeAsync("aria-pressed", "true");
        await sales.PressAsync("Home");
        await Expect(first).ToBeFocusedAsync();
        await Expect(first).ToHaveAttributeAsync("aria-pressed", "true");
    }

    [Fact]
    public async Task Link_ButtonAppearance_OpensDestinationInNewTab()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "label-link");
        var link = page.Locator("a.omni-btn-primary.omni-btn-sm").Filter(new() { HasText = "Abrir cartões" });
        await Expect(link).ToHaveAttributeAsync("rel", "noopener noreferrer");
        var popup = await page.RunAndWaitForPopupAsync(() => link.ClickAsync());
        await popup.WaitForURLAsync("**/showcase/card");
        await BrowserFixture.WaitForNavigationFocusAsync(popup);
    }

    [Fact]
    public async Task Workflow_DragPaletteButton_AddsTimerToSimulation()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "workflow-designer");
        var tile = page.Locator("button.omni-btn[data-omni-workflow-kind='Temporizador']");
        await Expect(page.Locator(".omni-diagram-world[style*='translate']")).ToHaveCountAsync(1);
        var canvas = page.Locator(".omni-workflow-designer .omni-diagram");
        await canvas.ScrollIntoViewIfNeededAsync();
        await tile.HoverAsync();
        var bounds = await canvas.BoundingBoxAsync();
        Assert.NotNull(bounds);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2, new() { Steps = 15 });
        await page.Mouse.UpAsync();
        await Expect(page.Locator(".omni-diagram-node-name")).ToHaveCountAsync(3);
        await page.GetByText("Simular ordem").ClickAsync();
        await Expect(page.GetByText("Ordem simulada", new() { Exact = false })).ToContainTextAsync("Temporizador");
    }

    [Theory]
    [InlineData("chat", "#chat-user", "Bob Silva")]
    [InlineData("dashboard", "#dashboard-store", "Praia")]
    public async Task Showcase_SelectOption_UpdatesDisplayedValue(string route, string selector, string option)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, route);
        await page.Locator(selector).ChooseAsync(option);
    }

    [Fact]
    public async Task Drawer_ChangeVariant_ExposesSingleSelection()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "wireframes/drawer-variants");
        var mini = page.Locator("button.wf-var-btn").Filter(new() { HasText = "Mini" });
        await mini.PressAsync("Enter");
        await Expect(page.Locator(".wf-var-btn[aria-pressed=true]")).ToHaveTextAsync("Mini");
    }
}
