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
}
