using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class OverlayInteractionBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Popover_EscapeInsidePanel_ReturnsToTrigger()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "Mais opções", Exact = true }).First;
        await trigger.ClickAsync();
        var panel = page.GetByRole(AriaRole.Dialog, new() { Name = "Mais opções" });
        await Expect(panel).ToBeVisibleAsync();
        var item = panel.Locator("button").First;
        await item.FocusAsync();
        await Expect(item).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(panel).ToBeHiddenAsync();
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Tooltip_NarrowViewportAfterScroll_RemainsVisibleAtEdge()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(360, 540);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tooltip");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var help = page.Locator(".omni-section-demo [aria-label=Ajuda]").First;
        await help.EvaluateAsync("e => e.scrollIntoView({block:'center'})");
        await help.HoverAsync();
        var tip = page.GetByRole(AriaRole.Tooltip);
        await Expect(tip).ToBeVisibleAsync();
        await Expect(tip).ToBeInViewportAsync(new() { Ratio = 0.99f });
    }
}
