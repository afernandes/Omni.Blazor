using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class NavigationFocusBrowserTests(BrowserFixture fixture, ITestOutputHelper output)
{
    [Fact]
    public async Task Navigation_ColdLoadAndReload_WaitsForHeadingBeforeOpeningSelector()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.AddInitScriptAsync("""
            window.addEventListener('focusin', event => {
                if (event.target?.tagName === 'H1') performance.mark('heading-focus');
            }, true);
            """);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await VerifyAsync(page);
        await page.ReloadAsync();
        await VerifyAsync(page);
    }

    private async Task VerifyAsync(IPage page)
    {
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var heading = page.Locator("h1").First;
        await Expect(heading).ToBeFocusedAsync();
        var measurements = await page.EvaluateAsync<string>("""
            () => {
                const entry = performance.getEntriesByType('navigation')[0];
                const focus = performance.getEntriesByName('heading-focus')[0];
                return JSON.stringify({
                    type: entry.type,
                    domMs: Math.round(entry.domContentLoadedEventEnd),
                    loadMs: Math.round(entry.loadEventEnd),
                    focusMs: Math.round(focus.startTime)
                });
            }
            """);
        output.WriteLine(measurements);
        var trigger = page.GetByRole(AriaRole.Combobox, new() { Name = "Ano", Exact = true });
        await trigger.PressAsync("ArrowDown");
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(trigger).ToBeFocusedAsync();
    }
}
