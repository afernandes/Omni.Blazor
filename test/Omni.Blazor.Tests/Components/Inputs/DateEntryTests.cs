using Bunit;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public class DateEntryTests : TestContextBase
{
    [Theory]
    [InlineData("2026-12-10")]
    [InlineData("2026-12-22")]
    [InlineData("2026-12-12")]
    [InlineData("2026-12-14")]
    [InlineData("2026-12-15")]
    public void Input_BlockedDay_RestoresPreviousDateWithoutPublishing(string text)
    {
        var published = new List<DateOnly?>();
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p
            .Add(c => c.Value, new DateOnly(2026, 12, 16))
            .Add(c => c.DateFormat, "yyyy-MM-dd")
            .Add(c => c.MinDate, new DateOnly(2026, 12, 11))
            .Add(c => c.MaxDate, new DateOnly(2026, 12, 21))
            .Add(c => c.DisableWeekends, true)
            .Add(c => c.DisabledDates, day => day.Day == 14)
            .Add(c => c.DateRender, args => args.Disabled = args.Date.Day == 15)
            .Add(c => c.ValueChanged, published.Add));

        cut.Find("input").Input(text);
        cut.Find("input").Blur();
        Assert.Empty(published);
        Assert.Equal("2026-12-16", cut.Find("input").GetAttribute("value"));
        cut.Find("input").Input("2026-12-21");
        Assert.Equal(new DateOnly(2026, 12, 21), Assert.Single(published));
    }

    [Fact]
    public void Input_CustomTimeFormat_RoundTripsAfterBlur()
    {
        TimeOnly? published = null;
        var cut = Render<OmniDatePicker<TimeOnly?>>(p => p
            .Add(c => c.DateFormat, "HH'h'mm")
            .Add(c => c.ValueChanged, value => published = value));
        cut.Find("input").Input("17h42");
        cut.Find("input").Blur();
        Assert.Equal(new TimeOnly(17, 42), published);
        Assert.Equal("17h42", cut.Find("input").GetAttribute("value"));
    }

    [Theory]
    [InlineData(10, 16)]
    [InlineData(16, 22)]
    [InlineData(16, 19)]
    [InlineData(17, 16)]
    public void ApplyPreset_InvalidEndpointOrOrder_KeepsDialogOpen(int start, int end)
    {
        var published = new List<DateOnly?>();
        var preset = new OmniDateRangePicker.DateRangePreset("Teste",
            () => (new DateOnly(2026, 12, start), new DateOnly(2026, 12, end)));
        var cut = Render<OmniDateRangePicker>(p => p
            .Add(c => c.Presets, new[] { preset })
            .Add(c => c.MinDate, new DateOnly(2026, 12, 11))
            .Add(c => c.MaxDate, new DateOnly(2026, 12, 21))
            .Add(c => c.DisableWeekends, true)
            .Add(c => c.FromChanged, published.Add)
            .Add(c => c.ToChanged, published.Add));
        cut.Find(".omni-daterange-input").Click();
        cut.Find(".omni-daterange-preset").Click();
        Assert.Empty(published);
        Assert.Equal("true", cut.Find(".omni-daterange-input").GetAttribute("aria-expanded"));
        Assert.NotEmpty(cut.Find("[role=alert]").TextContent);
    }

    [Fact]
    public void ApplyPreset_ValidEndpointsSpanningWeekend_PublishesBothDates()
    {
        var from = new DateOnly(2026, 12, 18);
        var to = from.AddDays(3);
        var published = new List<DateOnly?>();
        var preset = new OmniDateRangePicker.DateRangePreset("Teste", () => (from, to));
        var cut = Render<OmniDateRangePicker>(p => p
            .Add(c => c.Presets, new[] { preset })
            .Add(c => c.DisableWeekends, true)
            .Add(c => c.FromChanged, published.Add)
            .Add(c => c.ToChanged, published.Add));
        cut.Find(".omni-daterange-input").Click();
        cut.Find(".omni-daterange-preset").Click();
        Assert.Equal([from, to], published);
        Assert.Equal("false", cut.Find(".omni-daterange-input").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void SetAmPm_ToggleNoon_PreservesMinuteSecondAndFraction()
    {
        var time = new TimeOnly(0, 34, 56, 789);
        var cut = Render<OmniTimePicker>(p => p
            .Add(c => c.Time, time)
            .Add(c => c.HourFormat, "12")
            .Add(c => c.TimeChanged, value => time = value));
        cut.FindAll(".omni-time-ampm-btn")[1].Click();
        Assert.Equal(new TimeOnly(12, 34, 56, 789), time);
        cut.FindAll(".omni-time-ampm-btn")[0].Click();
        Assert.Equal(new TimeOnly(0, 34, 56, 789), time);
    }

    [Theory]
    [InlineData("12/31/2026")]
    [InlineData("03/04")]
    [InlineData("02/29/2024")]
    [InlineData("03/04/26")]
    public void Input_ExplicitDayFirst_RejectsFallbackToAmericanOrderOrIncompleteDate(string raw)
    {
        var values = new List<DateOnly?>();
        var cut = Render<OmniCultureScope>(p => p
            .Add(c => c.Culture, System.Globalization.CultureInfo.GetCultureInfo("en-US"))
            .AddChildContent<OmniDatePicker<DateOnly?>>(d => d
                .Add(c => c.DateFormat, "dd/MM/yyyy").Add(c => c.ValueChanged, values.Add)));
        cut.Find("input").Input(raw);
        Assert.Empty(values);
        cut.Find("input").Input("29/02/2024");
        Assert.Equal(new DateOnly(2024, 2, 29), Assert.Single(values));
    }

    [Fact]
    public void Render_FormatAndCultureChange_RefreshesTextWithoutPublishing()
    {
        var values = new List<DateOnly?>();
        var cut = Render<OmniCultureScope>(p => p
            .Add(c => c.Culture, System.Globalization.CultureInfo.GetCultureInfo("en-US"))
            .AddChildContent<OmniDatePicker<DateOnly?>>(d => d
                .Add(c => c.Value, new DateOnly(2026, 4, 3)).Add(c => c.ValueChanged, values.Add)));
        Assert.Equal("4/3/2026", cut.Find("input").GetAttribute("value"));
        cut.Render(p => p.Add(c => c.Culture, System.Globalization.CultureInfo.GetCultureInfo("pt-BR")));
        Assert.Equal("03/04/2026", cut.Find("input").GetAttribute("value"));
        cut.FindComponent<OmniDatePicker<DateOnly?>>().Render(p => p.Add(c => c.DateFormat, "yyyy-MM-dd"));
        Assert.Equal("2026-04-03", cut.Find("input").GetAttribute("value"));
        Assert.Empty(values);
    }

    [Fact]
    public void Input_IncompleteTimeOrDateTime_DoesNotInventDateOrMinutes()
    {
        var times = Render<OmniDatePicker<TimeOnly?>>(p => p.Add(c => c.DateFormat, "HH:mm:ss"));
        times.Find("input").Input("10:15");
        Assert.Null(times.Instance.Value);
        var dates = Render<OmniDatePicker<DateTime?>>(p => p.Add(c => c.DateFormat, "yyyy-MM-dd HH:mm"));
        dates.Find("input").Input("10:15");
        Assert.Null(dates.Instance.Value);
    }

    [Fact]
    public void Input_CustomParser_OverridesExactFormatWithoutFallback()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p
            .Add(c => c.DateFormat, "yyyy-MM-dd")
            .Add(c => c.ParseInput, text => text == "custom" ? new DateTime(2028, 2, 29) : null));
        cut.Find("input").Input("2026-03-04");
        Assert.Null(cut.Instance.Value);
        cut.Find("input").Input("custom");
        Assert.Equal(new DateOnly(2028, 2, 29), cut.Instance.Value);
    }

    [Theory]
    [InlineData("2026-03-08 02:30")]
    [InlineData("2026-11-01 01:30")]
    public void Input_DaylightTransitionWithoutOffset_RejectsMissingOrRepeatedHour(string text)
    {
        var cut = Render<OmniDatePicker<DateTimeOffset?>>(p => p
            .Add(c => c.TimeZone, TimeZoneInfo.FindSystemTimeZoneById("America/New_York"))
            .Add(c => c.DateFormat, "yyyy-MM-dd HH:mm"));
        cut.Find("input").Input(text);
        Assert.Null(cut.Instance.Value);
        cut.Find("input").Input("2026-03-08 03:30");
        Assert.Equal(new DateTimeOffset(2026, 3, 8, 7, 30, 0, TimeSpan.Zero), cut.Instance.Value);
    }

    [Fact]
    public void Input_RepeatedHourWithOffset_PreservesBothInstants()
    {
        var values = new List<DateTimeOffset?>();
        var cut = Render<OmniDatePicker<DateTimeOffset?>>(p => p
            .Add(c => c.TimeZone, TimeZoneInfo.FindSystemTimeZoneById("America/New_York"))
            .Add(c => c.DateFormat, "yyyy-MM-dd HH:mm zzz")
            .Add(c => c.ValueChanged, values.Add));
        cut.Find("input").Input("2026-11-01 01:30 -04:00");
        cut.Find("input").Input("2026-11-01 01:30 -05:00");
        Assert.Equal(2, values.Count);
        Assert.Equal(TimeSpan.FromHours(1), values[1] - values[0]);
        Assert.Equal(TimeSpan.FromHours(-5), values[1]?.Offset);
    }

    [Fact]
    public void Input_ZoneChangeAcrossMidnight_AppliesLimitsToDisplayedDay()
    {
        var cut = Render<OmniDatePicker<DateTimeOffset?>>(p => p
            .Add(c => c.DateFormat, "yyyy-MM-dd HH:mm zzz")
            .Add(c => c.TimeZone, TimeZoneInfo.Utc)
            .Add(c => c.MaxDate, new DateOnly(2026, 12, 31)));
        cut.Find("input").Input("2026-12-31 23:30 -03:00");
        Assert.Null(cut.Instance.Value);
        cut.Find("input").Input("2026-12-31 20:30 -03:00");
        cut.Find("input").Blur();
        Assert.Equal("2026-12-31 23:30 +00:00", cut.Find("input").GetAttribute("value"));
        cut.Render(p => p.Add(c => c.TimeZone, TimeZoneInfo.FindSystemTimeZoneById("America/New_York")));
        Assert.Equal("2026-12-31 18:30 -05:00", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void Input_WallTimeWithoutZone_PreservesOffsetAndRejectsUtcUnderflow()
    {
        var cut = Render<OmniDatePicker<DateTimeOffset?>>(p => p
            .Add(c => c.Value, new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.FromHours(3)))
            .Add(c => c.DateFormat, "yyyy-MM-dd HH:mm"));
        cut.Find("input").Input("2026-01-02 16:00");
        Assert.Equal(TimeSpan.FromHours(3), cut.Instance.Value?.Offset);
        cut.Find("input").Input("0001-01-01 00:00");
        Assert.Equal(2026, cut.Instance.Value?.Year);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ApplyPreset_PendingCallback_PublishesOnePairAndRespectsNewPopup(bool reopen)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var start = new DateOnly(2026, 12, 31);
        var preset = new OmniDateRangePicker.DateRangePreset("Virada", () => (start, start.AddDays(1)));
        var values = new List<DateOnly?>();
        var token = Xunit.TestContext.Current.CancellationToken;
        var cut = Render<OmniDateRangePicker>(p => p
            .Add(c => c.Presets, new[] { preset })
            .Add(c => c.FromChanged, async from =>
            {
                values.Add(from);
                entered.TrySetResult();
                await release.Task.WaitAsync(token);
            })
            .Add(c => c.ToChanged, values.Add));
        cut.Find(".omni-daterange-input").Click();
        var pending = cut.Find(".omni-daterange-preset").ClickAsync(new());
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
            Assert.True(cut.Find(".omni-daterange-preset").HasAttribute("disabled"));
            Assert.Equal("true", cut.Find("[role=dialog]").GetAttribute("aria-busy"));
            if (reopen)
            {
                await cut.InvokeAsync(cut.Instance.OnClickOutsideAsync);
                cut.Find(".omni-daterange-input").Click();
            }
        }
        finally
        {
            release.TrySetResult();
        }
        await pending.WaitAsync(TimeSpan.FromSeconds(5), token);
        Assert.Equal([start, start.AddDays(1)], values);
        Assert.Equal(reopen ? "true" : "false", cut.Find(".omni-daterange-input").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void SelectRange_ReverseAcrossNewYear_PublishesChronologicalEndpoints()
    {
        var values = new List<DateOnly?>();
        var cut = Render<OmniDateRangePicker>(p => p
            .Add(c => c.From, new DateOnly(2026, 12, 1)).Add(c => c.To, new DateOnly(2026, 12, 2))
            .Add(c => c.AutoApply, true)
            .Add(c => c.FromChanged, values.Add).Add(c => c.ToChanged, values.Add));
        cut.Find(".omni-daterange-input").Click();
        var grids = cut.FindAll(".omni-calendar-grid");
        grids[1].QuerySelectorAll(".omni-calendar-day:not(.omni-calendar-day-out)")
            .Single(day => day.TextContent.Trim() == "2").Click();
        cut.Find(".omni-calendar-grid").QuerySelectorAll(".omni-calendar-day:not(.omni-calendar-day-out)")
            .Single(day => day.TextContent.Trim() == "31").Click();
        Assert.Equal([new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 2)], values);
    }

    [Fact]
    public void KeyDown_EscapeOnCalendarTrigger_ClosesBeforeGridReceivesFocus()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>();
        var trigger = cut.Find(".omni-datepicker-trigger");
        trigger.Click();
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        trigger.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Escape", IsComposing = true });
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        trigger.KeyDown("Escape");
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Null(trigger.GetAttribute("aria-controls"));
        Assert.Empty(cut.FindAll("[role=dialog]"));
    }
}
