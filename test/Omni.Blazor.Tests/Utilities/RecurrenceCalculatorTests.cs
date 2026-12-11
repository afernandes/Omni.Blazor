using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Tests.Utilities;

public sealed class RecurrenceCalculatorTests
{
    [Fact]
    public void GetNextOccurrence_ReferenciaComOutroOffset_UsaInstanteExclusivo()
    {
        var rule = new RecurrenceRule(new(2026, 1, 1), new(9, 0), RecurrenceFrequency.Daily,
            TimeZoneId: "America/Sao_Paulo");
        var reference = new DateTimeOffset(2026, 12, 10, 13, 0, 0, TimeSpan.FromHours(1));

        Assert.Equal(reference.UtcDateTime, rule.GetNextOccurrence(reference.AddTicks(-1))!.Value.UtcDateTime);
        var next = rule.GetNextOccurrence(reference);
        Assert.Equal(reference.ToUniversalTime().AddDays(1), next);
        Assert.Equal(TimeSpan.Zero, next!.Value.Offset);
    }

    [Fact]
    public void GetNextOccurrences_LimitesEExclusao_ContaDesdeInicioDaSerie()
    {
        var rule = new RecurrenceRule(new(2026, 1, 1), new(9, 0), RecurrenceFrequency.Daily,
            Count: 4, Until: new(2026, 1, 31), ExcludedDates: new HashSet<DateOnly> { new(2026, 1, 3) });
        var reference = new DateTimeOffset(2026, 1, 2, 9, 0, 0, TimeSpan.Zero);
        Assert.Equal(reference.AddDays(2), Assert.Single(rule.GetNextOccurrences(reference, 5)));
        Assert.Null(rule.GetNextOccurrence(reference.AddDays(2)));
        Assert.Empty((rule with { Until = new(2026, 1, 3) }).GetNextOccurrences(reference, 5));
    }

    [Fact]
    public void GetNextOccurrences_IntervaloSemanalAntigo_MantemAncoraEPaginaSemDuplicar()
    {
        var rule = new RecurrenceRule(new(1900, 1, 3), new(9, 0), Interval: 2,
            WeekDays: new HashSet<DayOfWeek> { DayOfWeek.Monday, DayOfWeek.Friday });
        var reference = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
        var dates = rule.GetNextOccurrences(reference, 6);
        Assert.Equal(6, dates.Count);
        Assert.All(dates, date =>
        {
            Assert.True(date > reference);
            Assert.Contains(date.DayOfWeek, rule.WeekDays!);
            Assert.Equal(0, (DateOnly.FromDateTime(date.UtcDateTime).DayNumber / 7 - rule.Start.DayNumber / 7) % 2);
        });
        Assert.Equal(dates.Skip(3), rule.GetNextOccurrences(dates[2], 3));
    }

    [Fact]
    public void GetNextOccurrence_MesSemDia31_PulaMesSemPerderAncora()
    {
        var rule = new RecurrenceRule(new(2026, 1, 31), new(9, 0), RecurrenceFrequency.Monthly);
        var expected = new DateTimeOffset(2026, 3, 31, 9, 0, 0, TimeSpan.Zero);
        Assert.Equal(expected, rule.GetNextOccurrence(expected.AddMonths(-1)));
        Assert.Equal(rule.Start, DateOnly.FromDateTime(rule.GetNextOccurrence(DateTimeOffset.MinValue)!.Value.UtcDateTime));
    }

    [Fact]
    public void GetNextOccurrence_TransicoesDeVerao_PulaHorarioInexistenteEUsaPrimeiroAmbiguo()
    {
        var rule = new RecurrenceRule(new(2026, 1, 1), new(2, 30), RecurrenceFrequency.Daily,
            TimeZoneId: "America/New_York");
        var spring = new DateTimeOffset(2026, 3, 7, 7, 30, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2026, 3, 9, 6, 30, 0, TimeSpan.Zero), rule.GetNextOccurrence(spring));
        var fall = new DateTimeOffset(2026, 11, 1, 5, 30, 0, TimeSpan.Zero);
        var ambiguous = rule with { Time = new(1, 30) };
        Assert.Equal(fall, ambiguous.GetNextOccurrence(fall.AddTicks(-1)));
        Assert.Equal(fall.AddHours(25), ambiguous.GetNextOccurrence(fall));
    }

    [Fact]
    public void GetNextOccurrences_SerieLonga_ConsultaAlemDoLimiteDaPrevia()
    {
        var rule = new RecurrenceRule(new(1800, 1, 1), new(9, 0), RecurrenceFrequency.Daily);
        var reference = new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
        Assert.Equal(reference.AddDays(300), rule.GetNextOccurrences(reference, 300)[^1]);
        Assert.Empty(rule.GetNextOccurrences(DateTimeOffset.MaxValue, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => rule.GetNextOccurrences(reference, 0));
    }
}
