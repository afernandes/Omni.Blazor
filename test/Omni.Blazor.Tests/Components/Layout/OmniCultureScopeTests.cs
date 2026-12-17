using System.Globalization;
using Omni.Blazor;

namespace Omni.Blazor.Tests.Components.Layout;

public class OmniCultureScopeTests : TestContextBase
{
    [Theory]
    [InlineData("pt-BR", 4, 3, "9.007.199.254.740.993,01")]
    [InlineData("en-US", 3, 4, "9,007,199,254,740,993.01")]
    public void Input_CultureScope_ResolvesAmbiguousDatesAndKeepsExactDecimal(
        string cultureName, int month, int day, string number)
    {
        var culture = CultureInfo.GetCultureInfo(cultureName);
        var expected = new DateOnly(2026, month, day);
        DateOnly? selected = null;
        decimal? amount = null;
        var cut = Render<OmniCultureScope>(p => p
            .Add(c => c.Culture, culture)
            .AddChildContent<OmniDatePicker<DateOnly?>>(picker => picker
                .Add(c => c.ValueChanged, value => selected = value))
            .AddChildContent<OmniDateRangePicker>(range => range
                .Add(c => c.From, expected)
                .Add(c => c.To, expected.AddDays(1)))
            .AddChildContent<OmniNumeric<decimal>>(numeric => numeric
                .Add(c => c.ValueChanged, value => amount = value)));
        cut.Find(".omni-datepicker-input").Input("03/04/2026");
        cut.Find(".omni-numeric-input").Change(number);

        Assert.Equal(expected, selected);
        Assert.Contains(expected.ToString("d", culture), cut.Find(".omni-daterange-input").TextContent);
        Assert.Equal(9007199254740993.01m, amount);
    }

    [Fact]
    public void Cascades_formatting_and_ui_cultures_and_emits_language_metadata()
    {
        Services.AddOmniComponents();
        CultureInfo culture = CultureInfo.GetCultureInfo("en-US");

        var cut = Render<OmniCultureScope>(parameters => parameters
            .Add(component => component.Culture, culture)
            .Add(component => component.UICulture, culture)
            .AddChildContent<OmniAlert>(alert => alert.Add(component => component.Dismissible, true)));

        var root = cut.Find(".omni-culture-scope");
        Assert.Equal("en-US", root.GetAttribute("lang"));
        Assert.Equal("ltr", root.GetAttribute("dir"));
        Assert.Equal("Close", cut.Find(".omni-alert-close").GetAttribute("aria-label"));
    }

    [Fact]
    public void Infers_rtl_direction()
    {
        var cut = Render<OmniCultureScope>(parameters => parameters
            .Add(component => component.UICulture, CultureInfo.GetCultureInfo("ar-SA"))
            .AddChildContent("<span>مرحبا</span>"));

        Assert.Equal("rtl", cut.Find(".omni-culture-scope").GetAttribute("dir"));
    }
}
