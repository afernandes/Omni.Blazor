using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Tests.Utilities;

public sealed class RecurrenceCronTests
{
    [Theory]
    [InlineData(CronDialect.Unix, "30 2 * * *", RecurrenceFrequency.Daily)]
    [InlineData(CronDialect.Quartz, "0 30 2 * * ?", RecurrenceFrequency.Daily)]
    [InlineData(CronDialect.Unix, "30 2 * * MON,FRI", RecurrenceFrequency.Weekly)]
    [InlineData(CronDialect.Quartz, "0 30 2 ? * MON,FRI", RecurrenceFrequency.Weekly)]
    [InlineData(CronDialect.Unix, "30 2 31 * *", RecurrenceFrequency.Monthly)]
    [InlineData(CronDialect.Quartz, "0 30 2 31 * ?", RecurrenceFrequency.Monthly)]
    public void Export_RegraComContexto_PreservaOcorrenciasNaIdaEVolta(
        CronDialect dialect, string expected, RecurrenceFrequency frequency)
    {
        var rule = new RecurrenceRule(new(2026, 1, 31), new(2, 30), frequency, Count: 160,
            Until: new(2026, 12, 31), TimeZoneId: "America/New_York",
            WeekDays: new HashSet<DayOfWeek> { DayOfWeek.Monday, DayOfWeek.Friday },
            ExcludedDates: new HashSet<DateOnly> { new(2026, 3, 9) });

        Assert.Equal(expected, RecurrenceCron.Export(rule, dialect));
        var imported = Assert.IsType<RecurrenceRule>(RecurrenceCron.Import(expected, dialect, rule));
        Assert.Equal(RecurrenceCalculator.Preview(rule, 200).Occurrences.ToArray(),
            RecurrenceCalculator.Preview(imported, 200).Occurrences.ToArray());
    }

    [Theory]
    [InlineData("*/15 * * * *", CronDialect.Unix)]
    [InlineData("0 8 * * 8", CronDialect.Unix)]
    [InlineData("0 0 8 * * MON", CronDialect.Quartz)]
    [InlineData("0 8 * * MON", CronDialect.Quartz)]
    [InlineData("0 8 1 * MON", CronDialect.Unix)]
    public void Import_ExpressaoIncompativel_RecusaConversao(string expression, CronDialect dialect)
    {
        Assert.Null(RecurrenceCron.Import(expression, dialect, new(new(2026, 1, 1), new(9, 0))));
    }

    [Theory]
    [InlineData("0 8 * * 1-5", CronDialect.Unix)]
    [InlineData("0 0 8 ? * 2-6", CronDialect.Quartz)]
    public void Import_DiasNumericos_RespeitaDialeto(string expression, CronDialect dialect)
    {
        var rule = RecurrenceCron.Import(expression, dialect, new(new(2026, 1, 1), new(9, 0)));
        Assert.Equal(Enumerable.Range(1, 5).Select(i => (DayOfWeek)i), rule!.WeekDays!.Order());
    }

    [Fact]
    public void Export_IntervaloAncoradoOuSegundos_RecusaPerdaDePrecisao()
    {
        var rule = new RecurrenceRule(new(2026, 1, 31), new(9, 0), Interval: 2);
        Assert.Null(RecurrenceCron.Export(rule, CronDialect.Unix));
        Assert.Null(RecurrenceCron.Export(rule with { Interval = 1, Time = new(9, 0, 1) }, CronDialect.Quartz));
    }

    [Fact]
    public void Import_Dia31EmFevereiro_AvancaParaMarco()
    {
        var rule = RecurrenceCron.Import("0 8 31 * *", CronDialect.Unix, new(new(2026, 2, 1), new(9, 0)));
        Assert.Equal(new DateOnly(2026, 3, 31), rule!.Start);
    }
}
