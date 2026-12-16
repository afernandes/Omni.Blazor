using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class CalendarInteractionBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Calendar_ArrowThenTab_LeavesGridAndSelectionRestoresFocus()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("#date-d1");
        await input.ClickAsync();
        var grid = page.Locator("[data-omni-dpid]:has(#date-d1) .omni-calendar-grid");
        await Expect(grid).ToBeVisibleAsync();
        var before = await grid.GetAttributeAsync("aria-label");
        await grid.PressAsync("ArrowRight");
        await Expect(grid).Not.ToHaveAttributeAsync("aria-label", before!);
        var day = grid.Locator(".omni-calendar-day-focused");
        await Expect(day).ToHaveAttributeAsync("aria-label", (await grid.GetAttributeAsync("aria-label"))!);
        await grid.PressAsync("Tab");
        await Expect(grid).ToBeHiddenAsync();
        await Expect(page.Locator("#date-d2")).ToHaveAttributeAsync("aria-expanded", "true");
        await input.ClickAsync();
        await day.ClickAsync();
        await Expect(input).ToBeFocusedAsync();
        await Expect(grid).ToBeHiddenAsync();
    }

    [Fact]
    public async Task DateRangePicker_EscapeFromCalendar_RestoresTrigger()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.Locator(".omni-daterange-input").First;
        await trigger.ClickAsync();
        var dialog = page.Locator("[role=dialog]:has(.omni-calendar-grid)").First;
        await Expect(dialog).ToHaveAccessibleNameAsync(new System.Text.RegularExpressions.Regex(".+"));
        var grid = dialog.Locator(".omni-calendar-grid").First;
        await Expect(grid).ToBeVisibleAsync();
        await grid.FocusAsync();
        await Expect(grid).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(dialog).ToBeHiddenAsync();
    }
}
