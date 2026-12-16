using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class AdvancedControlAccessibilityBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("datagrid")]
    [InlineData("selection-extras")]
    [InlineData("entity-picker")]
    [InlineData("masked")]
    public async Task Showcase_AdvancedControls_HasNamedLandmarksAndAccessibleStructure(string route)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.Locator(".omni-section-demo").First).ToBeVisibleAsync();
        await Expect(page.Locator(".omni-grid[aria-busy=true]")).ToHaveCountAsync(0);
        var menus = page.Locator("nav.omni-panel-menu");
        await Expect(menus.First).ToBeAttachedAsync();
        var labels = await menus.EvaluateAllAsync<string[]>("items => items.map(x => x.getAttribute('aria-label') || '')");
        Assert.All(labels, label => Assert.False(string.IsNullOrWhiteSpace(label)));
        Assert.Equal(labels.Length, labels.Distinct().Count());

        await page.AddStyleTagAsync(new() { Content = "* { transition: none !important }" });
        foreach (var mode in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("mode => document.documentElement.dataset.theme = mode", mode);
            var report = await page.RunAxe();
            Assert.True(!report.Violations.Any(),
                $"{route}/{mode} " + string.Join(", ", report.Violations.Select(v => v.Id)));
        }
    }
}
