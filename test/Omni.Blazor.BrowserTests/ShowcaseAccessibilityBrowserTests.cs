using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ShowcaseAccessibilityBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Tabs_ManualActivation_MovesFocusBeforeSelecting()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "tabs");
        var group = page.Locator(".omni-tabs").First;
        var tabs = group.GetByRole(AriaRole.Tab);
        // Navigation focus can precede the lazy keyboard module. Home on the
        // first tab leaves selection unchanged and is cancelled only once bound.
        await using var ready = await page.WaitForFunctionAsync("""
            () => {
                const first = document.querySelector('.omni-tabs [role="tab"]');
                if (!first) return false;
                const home = new KeyboardEvent('keydown', { key: 'Home', bubbles: true, cancelable: true });
                return !first.dispatchEvent(home);
            }
            """);
        await tabs.First.FocusAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(tabs.Nth(1)).ToBeFocusedAsync();
        await Assertions.Expect(tabs.First).ToHaveAttributeAsync("aria-selected", "true");
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(tabs.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");
        await page.Keyboard.PressAsync("Home");
        await Assertions.Expect(tabs.First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowLeft");
        await Assertions.Expect(tabs.Last).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(tabs.First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("End");
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(tabs.Last).ToHaveAttributeAsync("aria-selected", "true");
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(group.GetByRole(AriaRole.Tabpanel)).ToBeFocusedAsync();
        Assert.DoesNotContain((await group.RunAxe()).Violations, v => v.Id.StartsWith("aria-"));
    }

    [Fact]
    public async Task ProgressCircular_Examples_ExposeOperationNames()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "progress-circular");
        var rings = page.Locator(".omni-progress-circular[role=progressbar]");
        Assert.True(await rings.CountAsync() >= 14);
        foreach (var ring in await rings.AllAsync())
            await Assertions.Expect(ring).ToHaveAccessibleNameAsync(new System.Text.RegularExpressions.Regex(@"\S"));
        foreach (var toggle in await page.Locator(".omni-section-code-toggle").AllAsync())
            await toggle.ClickAsync();
        var snippets = page.Locator(".omni-code-lang");
        await Assertions.Expect(snippets).ToHaveCountAsync(6);
        foreach (var snippet in await snippets.AllTextContentsAsync())
        {
            foreach (var line in snippet.Split('\n').Where(line => line.Contains("<OmniProgressCircular ")))
                Assert.Contains("AriaLabel=", line);
        }
        Assert.DoesNotContain((await page.RunAxe()).Violations, v => v.Id == "aria-progressbar-name");
    }

    [Fact]
    public async Task ApiTable_OverflowChanges_OffersKeyboardScrollingOnlyWhenNeeded()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "progress-circular");
        await page.SetViewportSizeAsync(360, 800);
        var region = page.Locator(".omni-api-table-scroll").First;
        await Assertions.Expect(region).ToHaveAttributeAsync("tabindex", "0");
        await Assertions.Expect(region).ToHaveAccessibleNameAsync(new System.Text.RegularExpressions.Regex(@"\S"));
        await region.FocusAsync();
        for (int i = 0; i < 20; i++) await page.Keyboard.PressAsync("ArrowRight");
        await page.WaitForFunctionAsync("() => { const e = document.querySelector('.omni-api-table-scroll'); return e.scrollLeft > 0 && e.scrollLeft + e.clientWidth >= e.scrollWidth - 1; }");
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(region).Not.ToBeFocusedAsync();
        await page.SetViewportSizeAsync(1600, 900);
        await Assertions.Expect(region).Not.ToHaveAttributeAsync("tabindex", "0");
    }

    [Fact]
    public async Task Rating_ReadOnlyAndEditable_UseSeparateSemantics()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "slider-rating");
        var rating = page.Locator(".omni-rating[role=img]").First;
        await Assertions.Expect(rating).ToHaveAccessibleNameAsync(new System.Text.RegularExpressions.Regex(@"4[.,]5"));
        Assert.DoesNotContain((await rating.RunAxe()).Violations, v => v.Id == "aria-allowed-attr");
        var slider = page.Locator(".omni-rating[role=slider]").First;
        await slider.PressAsync("Home");
        await Assertions.Expect(slider).ToHaveAttributeAsync("aria-valuenow", "0");
        await slider.PressAsync("ArrowRight");
        await Assertions.Expect(slider).ToHaveAttributeAsync("aria-valuenow", "1");
    }

    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }
}
