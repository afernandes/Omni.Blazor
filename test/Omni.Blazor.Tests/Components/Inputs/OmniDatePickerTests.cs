using Bunit;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

/// <summary>
/// Behavioural contract for <see cref="OmniDatePicker{TValue}"/>: input
/// rendering with placeholder, trigger button, and the cross-cutting splat.
/// Popover open/close uses the shared top-layer floating-popover lifecycle.
/// </summary>
public class OmniDatePickerTests : TestContextBase
{
    [Theory]
    [InlineData("dd/MM/yyyy", 4, 3)]
    [InlineData("MM/dd/yyyy", 3, 4)]
    public void OnInput_AmbiguousDate_UsesExplicitOrderAndKeepsUtcKind(string format, int month, int day)
    {
        DateTime? result = null;
        var cut = Render<OmniDatePicker<DateTime?>>(p => p
            .Add(c => c.Value, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc))
            .Add(c => c.DateFormat, format + " HH:mm")
            .Add(c => c.ValueChanged, value => result = value));
        cut.Find(".omni-datepicker-input").Input("03/04/2026 17:35");
        Assert.Equal(new DateTime(2026, month, day, 17, 35, 0, DateTimeKind.Utc), result);
        Assert.Equal(DateTimeKind.Utc, result?.Kind);
    }

    [Theory]
    [InlineData("2026-04-03T23:30:00-03:00", true)]
    [InlineData("2026-04-04T02:30:00Z", false)]
    public void OnInput_ExplicitInstant_PreservesUtcAcrossDayBoundary(string text, bool hasValue)
    {
        DateTime? result = null;
        var cut = Render<OmniDatePicker<DateTime?>>(p => p
            .Add(c => c.Value, hasValue ? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) : null)
            .Add(c => c.DateFormat, "yyyy-MM-dd'T'HH:mm:ssK")
            .Add(c => c.ValueChanged, value => result = value));
        cut.Find(".omni-datepicker-input").Input(text);
        Assert.Equal(new DateTime(2026, 4, 4, 2, 30, 0, DateTimeKind.Utc), result);
        Assert.Equal(DateTimeKind.Utc, result?.Kind);
    }

    [Fact]
    public void OnInput_TimeWithoutDate_DoesNotSelectToday()
    {
        var calls = 0;
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p
            .Add(c => c.ValueChanged, _ => calls++));
        cut.Find(".omni-datepicker-input").Input("13:45");
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Render_CollapsedTrigger_OmitsMissingPopupReference()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>();
        Assert.Null(cut.Find(".omni-datepicker-input").GetAttribute("aria-controls"));
    }

    [Fact]
    public void Renders_input_group_with_base_class()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>();

        var root = cut.Find("div.omni-datepicker");
        Assert.Contains("omni-input-group", root.ClassName);
        Assert.NotNull(cut.Find("input.omni-datepicker-input"));
    }

    [Fact]
    public void Renders_trigger_button_with_calendar_icon_for_date_value()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>();
        Assert.NotNull(cut.Find("button.omni-datepicker-trigger"));
    }

    [Fact]
    public void Collapsed_combobox_states_are_explicit_not_omitted()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>();

        // Um aria-expanded ausente não é "fechado": é "não abre nada".
        Assert.Equal("combobox", cut.Find("input.omni-datepicker-input").GetAttribute("role"));
        Assert.Equal("false", cut.Find("input.omni-datepicker-input").GetAttribute("aria-expanded"));
        Assert.Equal("false", cut.Find("button.omni-datepicker-trigger").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void Inline_mode_adds_inline_root_modifier()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p
            .Add(c => c.Inline, true));

        Assert.Contains("omni-datepicker-inline-root", cut.Find("div.omni-datepicker").ClassName);
    }

    [Fact]
    public void Disabled_propagates_to_input()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p.Add(c => c.Disabled, true));
        Assert.True(cut.Find("input").HasAttribute("disabled"));
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p.Add(c => c.Class, "custom-cls"));
        Assert.Contains("custom-cls", cut.Find("div.omni-datepicker").ClassName);
    }

    [Fact]
    public void Forwards_consumer_Style_to_root()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p.Add(c => c.Style, "min-width: 200px"));
        Assert.Equal("min-width: 200px", cut.Find("div.omni-datepicker").GetAttribute("style"));
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p
            .AddUnmatched("data-testid", "dp"));

        Assert.Equal("dp", cut.Find("div.omni-datepicker").GetAttribute("data-testid"));
    }

    [Fact]
    public async Task Dispose_NeverOpened_DoesNotCallBrowser()
    {
        Render<OmniDatePicker<DateOnly?>>();
        await DisposeComponentsAsync();
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "omniBlazor.unregisterClickOutside");
    }

    [Fact]
    public async Task Open_promotes_the_calendar_through_the_floating_popover_lifecycle()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>();

        await cut.Find("button.omni-datepicker-trigger").ClickAsync(new());

        var popover = cut.Find(".omni-datepicker-popover");
        Assert.Equal("manual", popover.GetAttribute("popover"));
        Assert.Equal("dialog", popover.GetAttribute("role"));
        Assert.False(string.IsNullOrWhiteSpace(popover.GetAttribute("aria-label")));
        Assert.Equal(popover.Id, cut.Find(".omni-datepicker-input").GetAttribute("aria-controls"));
        JSInterop.VerifyInvoke("omniBlazor.mountCalendar");

        await cut.InvokeAsync(cut.Instance.OnClickOutsideAsync);

        Assert.Empty(cut.FindAll(".omni-datepicker-popover"));
        JSInterop.VerifyInvoke("omniBlazor.unregisterClickOutside");
    }

    // ── ParameterState: derived state recomputes only when Value changes ──

    [Fact]
    public void Initial_Value_populates_text_on_first_render()
    {
        // DateFormat is stated rather than left to default: the default now follows the
        // culture's short pattern, so an assertion on dd/MM/yyyy would only hold on a
        // machine that happens to be pt-BR. What this test is about is the recompute and
        // the DOM reflecting the bound value, not which pattern the culture picks.
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p
            .Add(c => c.Value, new DateOnly(2025, 6, 4))
            .Add(c => c.DateFormat, "dd/MM/yyyy"));

        // DOM observation: the input value reflects the bound DateOnly.
        Assert.Equal("04/06/2025", cut.Find("input.omni-datepicker-input").GetAttribute("value"));
        Assert.Equal(1, cut.Instance.RecomputeCount);
    }

    [Fact]
    public void Recompute_does_not_fire_when_unrelated_params_change()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p
            .Add(c => c.Value, new DateOnly(2025, 6, 4)));

        var baseline = cut.Instance.RecomputeCount;
        cut.Render(p => p
            .Add(c => c.Class, "newcls")
            .Add(c => c.Style, "color: red")
            .AddUnmatched("data-foo", "bar"));

        Assert.Equal(baseline, cut.Instance.RecomputeCount);
    }

    [Fact]
    public void Recompute_fires_when_Value_changes()
    {
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p
            .Add(c => c.Value, new DateOnly(2025, 6, 4))
            .Add(c => c.DateFormat, "dd/MM/yyyy"));

        var baseline = cut.Instance.RecomputeCount;
        cut.Render(p => p.Add(c => c.Value, new DateOnly(2025, 7, 11)));

        Assert.Equal(baseline + 1, cut.Instance.RecomputeCount);
        Assert.Equal("11/07/2025", cut.Find("input.omni-datepicker-input").GetAttribute("value"));
    }
}
