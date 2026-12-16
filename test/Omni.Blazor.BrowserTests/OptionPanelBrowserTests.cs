using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class OptionPanelBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData(".omni-select-trigger")]
    [InlineData(".omni-autocomplete-input")]
    public async Task Listbox_KeyboardAndClipping_ExposesVisibleActiveOption(string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(390, 510);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.Locator($".omni-section-demo {selector}").First;
        await trigger.EvaluateAsync("""
            e => {
                e.closest('.omni-section-demo').style.overflow = 'hidden';
                e.scrollIntoView({ block: 'end' });
            }
            """);
        await trigger.ClickAsync();
        var panel = page.Locator(".omni-section-demo [role=listbox]:visible").First;
        await Expect(panel.Locator("[role=option]").First).ToBeVisibleAsync();
        await Expect(panel).ToHaveAttributeAsync("popover", "manual");
        await trigger.PressAsync("End");
        var last = panel.Locator("[role=option]").Last;
        await Expect(trigger).ToHaveAttributeAsync("aria-activedescendant", (await last.GetAttributeAsync("id"))!);
        await Expect(last).ToBeInViewportAsync();
        Assert.True(await last.EvaluateAsync<bool>("""
            e => {
                const r = e.getBoundingClientRect();
                return e.contains(document.elementFromPoint(r.x + r.width / 2, r.y + r.height / 2));
            }
            """));
        await trigger.PressAsync("Home");
        await Expect(trigger).ToHaveAttributeAsync("aria-activedescendant",
            (await panel.Locator("[role=option]").First.GetAttributeAsync("id"))!);
        await trigger.PressAsync("Escape");
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.Null(await trigger.GetAttributeAsync("aria-activedescendant"));
        await Expect(trigger).ToBeFocusedAsync();
    }
}
