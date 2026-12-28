using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class CalendarInteractionBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task ArrowRight_AnnotatedDay_DescribesFocusedDateWithoutHover()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.Locator("#date-d6").FocusAsync();
        var grid = page.Locator("[data-omni-dpid]:has(#date-d6) :popover-open .omni-calendar-grid");
        await Expect(grid).ToBeVisibleAsync();
        await grid.FocusAsync();
        await Expect(grid).ToBeFocusedAsync();
        for (var i = 0; i < 7; i++)
        {
            var previous = await grid.GetAttributeAsync("aria-label");
            await grid.PressAsync("ArrowRight");
            await Expect(grid).Not.ToHaveAttributeAsync("aria-label", previous!);
            var day = grid.Locator(".omni-calendar-day-focused");
            if (await day.GetAttributeAsync("aria-description") is not { Length: > 0 } text) continue;
            await Expect(day).ToHaveAccessibleDescriptionAsync(text);
            await Expect(grid).ToHaveAccessibleDescriptionAsync(text);
            await Expect(grid).ToBeFocusedAsync();
            return;
        }
        Assert.Fail("Expected a holiday or Sunday within a week.");
    }

    [Theory]
    [InlineData("#date-d6")]
    [InlineData(".omni-daterange-input")]
    public async Task Hover_AnnotatedDate_ShowsTooltipAboveCalendar(string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.Locator(selector).Last.ClickAsync();
        var day = page.Locator(":popover-open .omni-calendar-day:disabled:not(.omni-calendar-day-out)").First;
        await day.HoverAsync(new() { Timeout = 5000 });
        var tip = page.GetByRole(AriaRole.Tooltip);
        await Expect(tip).ToContainTextAsync("Domingo");
        // The tooltip is normally transparent to hit testing. Probe its actual paint order.
        Assert.True(await tip.EvaluateAsync<bool>("""
            el => {
                const rect = el.getBoundingClientRect();
                const previous = el.style.pointerEvents;
                el.style.pointerEvents = 'auto';
                try {
                    const top = document.elementFromPoint(rect.x + rect.width / 2, rect.y + rect.height / 2);
                    return el.contains(top);
                } finally {
                    el.style.pointerEvents = previous;
                }
            }
            """));
        await page.Mouse.MoveAsync(1, 1);
        await Expect(tip).ToHaveCountAsync(0);
        await Expect(day).ToBeVisibleAsync();

        await day.HoverAsync();
        await Expect(tip).ToBeVisibleAsync();
        await page.Locator(":popover-open .omni-calendar-grid").First.PressAsync("Escape");
        await Expect(day).ToHaveCountAsync(0);
        await Expect(tip).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task DatePicker_BlurAfterBlockedDayOrTime_RestoresValidDisplay()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var date = page.Locator("#date-d5");
        await date.FillAsync("16/12/2026");
        await date.BlurAsync();
        await Expect(date).ToHaveValueAsync("16/12/2026");
        await date.FillAsync("19/12/2026");
        await date.BlurAsync();
        await Expect(date).ToHaveValueAsync("16/12/2026");

        var time = page.Locator("#date-tReminder");
        await time.FillAsync("17:42:05");
        await time.BlurAsync();
        await time.FillAsync("25:72:99");
        await time.BlurAsync();
        await Expect(time).ToHaveValueAsync("17:42:05");
    }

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

    [Fact]
    public async Task Input_ManualTypingAndComposition_PreservesFocusAndCommitsOnlyCompletedDate()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("#date-d1");
        await Expect(input).ToHaveAttributeAsync("data-omni-date-ready", "true");
        await input.ClickAsync();
        await Expect(input).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(input).ToBeFocusedAsync();
        await input.PressSequentiallyAsync("29/02/2024");
        await input.PressAsync("Enter");
        await Expect(input).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(input).ToHaveValueAsync("29/02/2024");
        await input.ClickAsync();
        await input.EvaluateAsync("""
            el => {
                el.dispatchEvent(new CompositionEvent('compositionstart', { bubbles: true }));
                el.value = '01/01/2025';
                el.dispatchEvent(new InputEvent('input', { bubbles: true, isComposing: true }));
                el.value = '31/02/2025';
                el.dispatchEvent(new CompositionEvent('compositionend', { bubbles: true }));
                el.dispatchEvent(new InputEvent('input', { bubbles: true }));
            }
            """);
        await input.PressAsync("Escape");
        await Expect(input).ToHaveValueAsync("29/02/2024");
        await input.PressAsync("ArrowDown");
        var grid = page.Locator("[data-omni-dpid]:has(#date-d1) .omni-calendar-grid");
        await Expect(grid).ToBeFocusedAsync();
        Assert.True(await grid.EvaluateAsync<bool>("""
            el => el.dispatchEvent(new KeyboardEvent('keydown', {
                key: 'Enter', isComposing: true, bubbles: true, cancelable: true
            }))
            """));
        await Expect(grid).ToBeVisibleAsync();
        await grid.PressAsync("Escape");
        await Expect(input).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Input_PastedOffset_DisplaysUtcDayAfterBlur()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("#date-instant");
        await input.FillAsync("2028-02-29 23:30 -03:00");
        await input.BlurAsync();
        await Expect(input).ToHaveValueAsync("2028-03-01 02:30 +00:00");
    }

    [Fact]
    public async Task Navigate_MonthButtonThenEnter_SelectsVisibleLeapDay()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var date = page.Locator("#date-d1");
        await date.FillAsync("31/01/2024");
        await date.PressAsync("Enter");
        await Expect(date).ToHaveAttributeAsync("aria-expanded", "false");
        await date.ClickAsync();
        var popup = page.Locator("[data-omni-dpid]:has(#date-d1) :popover-open");
        await popup.Locator(".omni-calendar-nav").Last.ClickAsync();
        await Expect(popup.Locator(".omni-calendar-day-focused")).ToHaveTextAsync("29");
        await popup.Locator(".omni-calendar-grid").PressAsync("Enter");
        await Expect(date).ToHaveValueAsync("29/02/2024");
        await Expect(date).ToBeFocusedAsync();
    }

    [Fact]
    public async Task VirtualKeyboard_EightDigits_PublishesOnlyCompleteLeapDate()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var scope = page.GetByTestId("date-terminal");
        var input = scope.Locator("input");
        await Expect(input).ToHaveAttributeAsync("data-omni-date-ready", "true");
        await input.FocusAsync();
        await Expect(input).ToHaveAttributeAsync("aria-expanded", "true");
        await input.PressAsync("Escape");
        await Expect(input).ToHaveAttributeAsync("aria-expanded", "false");
        foreach (var digit in "2902202")
            await scope.Locator($"[data-vk-text='{digit}']:visible").First.TapAsync();
        await Expect(scope.Locator("output")).ToHaveTextAsync("—");
        await scope.Locator("[data-vk-text='4']:visible").First.TapAsync();
        await scope.Locator("[data-vk-action=Enter]:visible").First.TapAsync();
        await Expect(scope.Locator("output")).ToHaveTextAsync("29/02/2024");
        await Expect(input).ToHaveValueAsync("29022024");
    }
}
