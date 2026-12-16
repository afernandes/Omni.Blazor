using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class OverlayAccessibilityBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("dialog")]
    [InlineData("bottom-sheet")]
    [InlineData("popover")]
    [InlineData("tooltip")]
    [InlineData("context-menu")]
    [InlineData("notification")]
    [InlineData("panel-menu")]
    [InlineData("menubar")]
    [InlineData("tabs")]
    [InlineData("accordion")]
    [InlineData("stepper")]
    [InlineData("wireframes/drawer-variants")]
    public async Task Showcase_OverlayAndNavigation_FitsViewportAndPassesAxe(string route)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.Locator("h1").First).ToBeVisibleAsync();
        await page.AddStyleTagAsync(new() { Content = "* { transition: none !important; animation: none !important; }" });
        foreach (var (width, theme) in new[] { (1280, "light"), (360, "dark") })
        {
            await page.SetViewportSizeAsync(width, 800);
            await page.EvaluateAsync("mode => document.documentElement.dataset.theme = mode", theme);
            var report = await page.RunAxe();
            Assert.True(!report.Violations.Any(),
                $"{route}/{theme} " + string.Join(", ", report.Violations.Select(v => v.Id)));
            var overflow = await page.EvaluateAsync<int>("document.documentElement.scrollWidth - document.documentElement.clientWidth");
            Assert.InRange(overflow, 0, 1);
        }
    }
}
