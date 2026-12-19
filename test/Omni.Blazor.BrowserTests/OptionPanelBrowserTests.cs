using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class OptionPanelBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("ArrowDown")]
    [InlineData("ArrowUp")]
    public async Task Select_OpeningWithArrow_PreventsPageScroll(string key)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(360, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.GetByRole(AriaRole.Combobox, new() { Name = "Ano", Exact = true });
        await trigger.EvaluateAsync("""
            e => {
                e.scrollIntoView({ block: 'center', behavior: 'instant' });
                e.addEventListener('keydown', event => queueMicrotask(() => {
                    e.dataset.prevented = String(event.defaultPrevented);
                }), { once: true });
            }
            """);
        await trigger.FocusAsync();
        var top = await trigger.EvaluateAsync<double>("e => e.getBoundingClientRect().top");
        await page.Keyboard.PressAsync(key);
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        Assert.Equal("true", await trigger.GetAttributeAsync("data-prevented"));
        await Expect(trigger).ToBeFocusedAsync();
        Assert.InRange(await trigger.EvaluateAsync<double>("e => e.getBoundingClientRect().top"), top - 1, top + 1);
    }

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
                e.scrollIntoView({ block: 'end', behavior: 'instant' });
            }
            """);
        await trigger.ClickAsync();
        var panel = page.Locator(".omni-section-demo [role=listbox]:visible").First;
        await Expect(panel.Locator("[role=option]").First).ToBeVisibleAsync();
        await Expect(panel.Locator("xpath=..")).ToHaveAttributeAsync("popover", "manual");
        await Expect(trigger).ToHaveAttributeAsync("aria-controls", (await panel.GetAttributeAsync("id"))!);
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
        await Expect(panel.Locator("[role=option]").First).ToBeInViewportAsync();
        await Expect(trigger).ToBeFocusedAsync();
        await trigger.PressAsync("Escape");
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.Null(await trigger.GetAttributeAsync("aria-activedescendant"));
        await Expect(trigger).ToBeFocusedAsync();
    }
}
