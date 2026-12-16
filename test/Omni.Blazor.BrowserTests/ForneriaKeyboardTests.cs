using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ForneriaKeyboardTests(BrowserFixture fixture)
{
    [Fact]
    public async Task UserMenu_EnterAndSpace_EscapeReturnsFocus()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/topnav");
        await Expect(page.Locator(".omni-hd-user").First).ToHaveAttributeAsync("data-interactive", "true");
        var trigger = page.Locator("button.omni-hd-user-trigger").First;
        foreach (var key in new[] { "Enter", "Space" })
        {
            await trigger.PressAsync(key);
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
            await page.Keyboard.PressAsync("Tab");
            var item = page.Locator(".omni-hd-user-menu button").First;
            await Expect(item).ToBeFocusedAsync();
            await item.PressAsync("Escape");
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
            await Expect(trigger).ToBeFocusedAsync();
        }
    }

    [Fact]
    public async Task Kds_KeyboardToggle_AnnouncesAndRevertsState()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/kds");
        await Expect(page.Locator(".omni-k-top").First).ToHaveAttributeAsync("data-interactive", "true");
        var item = page.Locator("button.omni-k-item").First;
        var initial = await item.GetAttributeAsync("aria-pressed");
        Assert.NotNull(initial);
        await item.PressAsync("Space");
        await Expect(item).ToHaveAttributeAsync("aria-pressed", initial == "true" ? "false" : "true");
        await Expect(item).ToBeFocusedAsync();
        await item.PressAsync("Enter");
        await Expect(item).ToHaveAttributeAsync("aria-pressed", initial);
    }

    [Fact]
    public async Task Cart_KeyboardNavigation_RestoresFocusOnReturn()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/cardapio");
        await Expect(page.Locator(".omni-cd-frame").First).ToHaveAttributeAsync("data-interactive", "true");
        await page.Locator("button:has(.omni-cd-thumb-drink)").First.ClickAsync();
        var cart = page.Locator("button.omni-cd-cart-bar");
        foreach (var key in new[] { "Enter", "Space" })
        {
            await cart.PressAsync(key);
            await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Seu pedido" })).ToBeFocusedAsync();
            await page.GetByRole(AriaRole.Button, new() { Name = "Voltar", Exact = true }).PressAsync("Enter");
            await Expect(cart).ToBeFocusedAsync();
        }
    }
}
