using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ReviewAccessibilityBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("datafilter", ".omni-input-clear")]
    [InlineData("datepicker", ".omni-datepicker-trigger")]
    [InlineData("numeric", ".omni-numeric-spinner button")]
    [InlineData("password-strength", "button.omni-input-group-ico")]
    public async Task Render_InputActions_HasMinimumTargetSize(string route, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var targets = page.Locator($"{selector}:visible");
        await Expect(targets.First).ToBeVisibleAsync();
        foreach (var target in await targets.AllAsync())
        {
            var bounds = await target.BoundingBoxAsync();
            Assert.True(bounds is { Width: >= 24, Height: >= 24 }, $"{route}: {bounds?.Width} x {bounds?.Height}");
        }
    }

    [Theory]
    [InlineData("a11y")]
    [InlineData("form-validation")]
    [InlineData("appearance-toggle")]
    [InlineData("fab")]
    public async Task Render_ApiTables_AlignsEveryRowWithColumnHeaders(string route)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var tables = page.Locator("table.omni-api-table");
        await Expect(tables.First).ToBeAttachedAsync();
        Assert.True(await tables.EvaluateAllAsync<bool>("""
            tables => tables.length > 0 && tables.every(table => {
                const headers = table.querySelectorAll("thead th[scope=col]");
                const rows = table.querySelectorAll("tbody tr");
                return headers.length >= 3 && rows.length > 0 &&
                    [...rows].every(row => row.cells.length === headers.length);
            })
            """));
    }
}
