using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class OmniRecurrenceEditorTests : TestContextBase
{
    [Fact]
    public void Render_RegraMensal_DemonstraPreviaEAtributos()
    {
        var view = Render<OmniRecurrenceEditor>(p => p.Add(x => x.Value, new RecurrenceRule(new(2026, 1, 31), new(9, 0), RecurrenceFrequency.Monthly, Count: 3))
            .Add(x => x.Class, "custom").Add(x => x.Style, "margin:1px").AddUnmatched("data-test", "recurrence"));
        Assert.Equal(3, view.FindAll("ol li").Count);
        Assert.Contains("2026-03-31", view.FindAll("time")[1].GetAttribute("datetime"));
        Assert.EndsWith("custom", view.Find(".omni-recurrence-editor").ClassName);
    }

    [Fact]
    public void Preview_HorarioInexistenteNoDst_PulaDataInvalida()
    {
        var result = RecurrenceCalculator.Preview(new(new(2026, 3, 7), new(2, 30), RecurrenceFrequency.Daily, TimeZoneId: "America/New_York"), 3);
        Assert.Equal(new DateTimeOffset(2026, 3, 7, 7, 30, 0, TimeSpan.Zero), result.Occurrences[0]);
        Assert.Equal(new DateTimeOffset(2026, 3, 9, 6, 30, 0, TimeSpan.Zero), result.Occurrences[1]);
    }

    [Fact]
    public void Preview_ExclusaoEHorizonte_RespeitaLimites()
    {
        var result = RecurrenceCalculator.Preview(new(new(2026, 1, 1), new(9, 0), RecurrenceFrequency.Daily,
            ExcludedDates: new HashSet<DateOnly> { new(2026, 1, 1) }), 10, 2);
        Assert.Single(result.Occurrences);
        Assert.True(result.HorizonReached);
    }
}
