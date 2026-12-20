using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class GridFeatureAccessibilityTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("datagrid")]
    [InlineData("entity-picker")]
    [InlineData("pivot")]
    public async Task Keyboard_InteractiveGridTools_ExposeNamesAndRoles(string route)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        if (route == "datagrid")
        {
            var grid = page.GetByTestId("grid-forecast");
            await AuditAsync(grid);
            var settings = grid.Locator(".omni-grid-colmenu-wrap button").First;
            await settings.PressAsync("Enter");
            await Expect(settings).ToHaveAttributeAsync("aria-expanded", "true");
            var move = grid.Locator(".omni-grid-colmenu-item").Filter(new() { HasText = "Código" }).Locator("button").Nth(1);
            await move.PressAsync("Enter");
            await Expect(grid.Locator("th[aria-colindex='1']").First).ToContainTextAsync("Referência");
            await Expect(move).ToBeFocusedAsync();
        }
        else if (route == "entity-picker")
        {
            var picker = page.GetByTestId("entity-picker-multiple");
            await AuditAsync(picker);
            var trigger = picker.Locator(".omni-entity-picker-trigger");
            await trigger.PressAsync("Enter");
            var panel = page.Locator(".omni-entity-picker-panel");
            await Expect(panel).ToBeVisibleAsync();
            await AuditAsync(panel);
            var checkbox = panel.Locator("tbody input[type=checkbox]").First;
            await checkbox.PressAsync("Space");
            await Expect(checkbox).ToBeCheckedAsync();
            await checkbox.PressAsync("Escape");
            await Expect(panel).ToHaveCountAsync(0);
            await Expect(trigger).ToBeFocusedAsync();
        }
        else
        {
            var config = page.Locator(".omni-pivot-config").First;
            await config.Locator("summary").PressAsync("Enter");
            await Expect(config.Locator(".omni-pivot-fields")).ToBeVisibleAsync();
            await AuditAsync(config.Locator(".."));
        }
    }

    private static async Task AuditAsync(ILocator scope)
    {
        var report = await scope.RunAxe();
        Assert.True(report.Violations is null || !report.Violations.Any(),
            string.Join(Environment.NewLine, report.Violations?.SelectMany(v =>
                v.Nodes.Take(2).Select(n => $"{v.Id} {n.Html}")) ?? []));
    }
}
