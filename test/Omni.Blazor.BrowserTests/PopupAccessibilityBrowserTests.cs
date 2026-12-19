using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class PopupAccessibilityBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("select", ".omni-select-trigger")]
    [InlineData("select", ".omni-autocomplete-input")]
    [InlineData("datepicker", ".omni-datepicker-trigger")]
    [InlineData("datepicker", ".omni-daterange-input")]
    [InlineData("fab", ".omni-fab-trigger")]
    [InlineData("data-grid-form", ".omni-data-grid-form-more-actions")]
    public async Task Toggle_Popup_OnlyReferencesMountedContent(string route, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.Locator($"{selector}:visible:enabled").First;
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.Null(await trigger.GetAttributeAsync("aria-controls"));

        await trigger.ClickAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        var id = await trigger.GetAttributeAsync("aria-controls");
        Assert.False(string.IsNullOrWhiteSpace(id));
        await Expect(page.Locator($"[id='{id}']")).ToHaveCountAsync(1);

        if (route == "data-grid-form")
            await page.WaitForFunctionAsync("() => document.activeElement?.getAttribute('role') === 'menuitem'");
        else if (route == "fab")
        {
            var first = page.Locator($"[id='{id}'] button:enabled").First;
            await Expect(first).ToBeFocusedAsync();
            Assert.True(await first.EvaluateAsync<bool>("""
                button => {
                    for (const isComposing of [true, false]) {
                        const key = new KeyboardEvent('keydown', {
                            key: 'Escape', bubbles: true, cancelable: true, isComposing
                        });
                        if (!isComposing) key.preventDefault();
                        button.dispatchEvent(key);
                        if (document.activeElement !== button) return false;
                    }
                    return true;
                }
                """));
        }
        else if (route == "datepicker")
            await trigger.FocusAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(page.Locator($"[aria-controls='{id}']")).ToHaveCountAsync(0);
        if (route == "fab") await Expect(trigger).ToBeFocusedAsync();
    }
}
