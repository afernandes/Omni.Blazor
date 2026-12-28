using Bunit;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

/// <summary>
/// Behavioural contract for <see cref="OmniCalendar"/>: grid rendering,
/// navigation buttons, selected-day class, and the cross-cutting splat.
/// </summary>
public class OmniCalendarTests : TestContextBase
{
    [Theory]
    [InlineData(false, "ArrowLeft", "PageUp")]
    [InlineData(true, "ArrowRight", "PageDown")]
    public void Navigate_DateOnlyBoundary_PreventsInvalidDaysAndYears(bool last, string arrow, string page)
    {
        var day = last ? DateOnly.MaxValue : DateOnly.MinValue;
        var cut = Render<OmniCalendar>(p => p
            .Add(c => c.Selected, day)
            .Add(c => c.FirstDayOfWeek, DayOfWeek.Sunday)
            .Add(c => c.ShowWeekNumbers, true));
        cut.Find(".omni-calendar-grid").KeyDown(arrow);
        cut.Find(".omni-calendar-grid").KeyDown(page);
        Assert.Equal(day.Day.ToString(), cut.Find(".omni-calendar-day-focused").TextContent.Trim());
        cut.Find(".omni-calendar-title-btn").Click();
        Assert.All(cut.FindAll(".omni-calendar-year"), year => Assert.InRange(int.Parse(year.TextContent), 1, 9999));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeyDown_AnnotatedDay_UpdatesDescriptionWithoutOpeningPopup(bool useTitle)
    {
        var date = new DateOnly(2026, 12, 24);
        var cut = Render<OmniCalendar>(p => p
            .Add(c => c.Selected, date)
            .Add(c => c.DateRender, args =>
            {
                if (args.Date != date.AddDays(1)) return;
                if (useTitle) args.Attributes["title"] = "Holiday";
                else args.Tooltip = "Holiday";
            }));
        var grid = cut.Find(".omni-calendar-grid");
        grid.KeyDown("ArrowRight");
        var day = cut.Find(".omni-calendar-day-focused");
        Assert.Equal("Holiday", day.GetAttribute("aria-description"));
        Assert.False(day.HasAttribute("title"));
        var id = grid.GetAttribute("aria-describedby");
        Assert.False(string.IsNullOrEmpty(id));
        Assert.Equal("Holiday", cut.Find($"#{id}").TextContent);
        grid.KeyDown("ArrowLeft");
        Assert.Empty(cut.Find($"#{id}").TextContent);
        Assert.Empty(cut.FindAll("[role=tooltip]"));
    }

    [Fact]
    public void KeyDown_ArrowWithGridAlreadyFocused_DoesNotScheduleAnotherFocus()
    {
        var cut = Render<OmniCalendar>(p => p.Add(c => c.AutoFocus, true));
        var focus = Assert.Single(JSInterop.Invocations,
            call => call.Identifier.EndsWith(".focus", StringComparison.Ordinal));
        var grid = cut.Find(".omni-calendar-grid");
        grid.KeyDown("ArrowRight");
        grid.KeyDown("PageDown");
        Assert.Single(JSInterop.Invocations, call => call.Identifier == focus.Identifier);
    }

    [Fact]
    public void Renders_calendar_with_base_class()
    {
        var cut = Render<OmniCalendar>();
        Assert.NotNull(cut.Find("div.omni-calendar"));
        // 42 day cells regardless of month length (6 weeks).
        Assert.Equal(42, cut.FindAll("button.omni-calendar-day").Count);
    }

    [Fact]
    public void Renders_nav_buttons_by_default()
    {
        var cut = Render<OmniCalendar>();
        // Prev + next chevrons.
        Assert.NotEmpty(cut.FindAll("button.omni-calendar-nav"));
    }

    [Fact]
    public void ShowPrevButton_false_hides_prev_chevron()
    {
        var cut = Render<OmniCalendar>(p => p.Add(c => c.ShowPrevButton, false));
        // Only the next chevron should remain.
        Assert.Single(cut.FindAll("button.omni-calendar-nav"));
    }

    [Fact]
    public void Selected_day_renders_with_selected_modifier()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var cut = Render<OmniCalendar>(p => p
            .Add(c => c.Selected, today)
            .Add(c => c.ViewMonth, today));

        Assert.NotEmpty(cut.FindAll("button.omni-calendar-day-selected"));
    }

    [Fact]
    public void OnDateSelected_fires_when_a_day_is_clicked()
    {
        DateOnly? captured = null;
        var cut = Render<OmniCalendar>(p => p
            .Add(c => c.OnDateSelected, d => captured = d));

        cut.FindAll("button.omni-calendar-day")[10].Click();
        Assert.NotNull(captured);
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniCalendar>(p => p.Add(c => c.Class, "custom-cls"));
        Assert.Contains("custom-cls", cut.Find("div.omni-calendar").ClassName);
    }

    [Fact]
    public void Forwards_consumer_Style_to_root()
    {
        var cut = Render<OmniCalendar>(p => p.Add(c => c.Style, "margin: 4px"));
        Assert.Equal("margin: 4px", cut.Find("div.omni-calendar").GetAttribute("style"));
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniCalendar>(p => p
            .AddUnmatched("data-testid", "cal"));

        Assert.Equal("cal", cut.Find("div.omni-calendar").GetAttribute("data-testid"));
    }

    // ── ParameterState: view rebuild only on tracked params ──

    [Fact]
    public void View_state_populates_on_initial_render()
    {
        var cut = Render<OmniCalendar>();
        // 42 day cells must be present from the very first detect cycle.
        Assert.Equal(42, cut.FindAll("button.omni-calendar-day").Count);
        Assert.True(cut.Instance.RecomputeCount >= 1);
    }

    [Fact]
    public void Recompute_does_not_fire_when_unrelated_params_change()
    {
        var cut = Render<OmniCalendar>();
        var baseline = cut.Instance.RecomputeCount;

        cut.Render(p => p
            .Add(c => c.Class, "newcls")
            .Add(c => c.Style, "color: red")
            .AddUnmatched("data-foo", "bar"));

        Assert.Equal(baseline, cut.Instance.RecomputeCount);
    }

    [Fact]
    public void Recompute_fires_when_Selected_changes()
    {
        var cut = Render<OmniCalendar>(p => p
            .Add(c => c.ViewMonth, new DateOnly(2025, 1, 1)));

        var baseline = cut.Instance.RecomputeCount;
        cut.Render(p => p
            .Add(c => c.Selected, new DateOnly(2025, 1, 15)));

        Assert.True(cut.Instance.RecomputeCount > baseline);
        // DOM observation: at least one cell now carries the selected modifier.
        Assert.NotEmpty(cut.FindAll("button.omni-calendar-day-selected"));
    }

    [Fact]
    public void Move_JanuaryToFebruary_EnterSelectsVisibleLeapDay()
    {
        var selected = new List<DateOnly>();
        var cut = Render<OmniCalendar>(p => p
            .Add(c => c.Selected, new DateOnly(2024, 1, 31))
            .Add(c => c.OnDateSelected, selected.Add));
        cut.FindAll(".omni-calendar-nav")[1].Click();
        cut.Find(".omni-calendar-grid").KeyDown("Enter");
        Assert.Equal(new DateOnly(2024, 2, 29), Assert.Single(selected));
        cut.Find(".omni-calendar-title-btn").Click();
        cut.FindAll(".omni-calendar-year").Single(button => button.TextContent == "2025").Click();
        cut.Find(".omni-calendar-grid").KeyDown("Enter");
        Assert.Equal(new DateOnly(2025, 2, 28), selected.Last());
    }

    [Fact]
    public void Render_ControlledMonthWithEarlierRange_FocusesVisibleMonthAndComputesOnce()
    {
        var selected = new List<DateOnly>();
        var cut = Render<OmniCalendar>(p => p
            .Add(c => c.ViewMonth, new DateOnly(2027, 1, 1))
            .Add(c => c.RangeStart, new DateOnly(2026, 12, 20))
            .Add(c => c.OnDateSelected, selected.Add));
        Assert.Equal(1, cut.Instance.RecomputeCount);
        cut.Find(".omni-calendar-grid").KeyDown("Enter");
        Assert.Equal(1, Assert.Single(selected).Month);
        Assert.Equal(2027, selected[0].Year);
    }

    [Fact]
    public void KeyDown_ComposingEnter_DoesNotSelectDate()
    {
        var selected = new List<DateOnly>();
        var cut = Render<OmniCalendar>(p => p.Add(c => c.OnDateSelected, selected.Add));
        cut.Find(".omni-calendar-grid").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs
        {
            Key = "Enter",
            IsComposing = true
        });
        Assert.Empty(selected);
    }
}
