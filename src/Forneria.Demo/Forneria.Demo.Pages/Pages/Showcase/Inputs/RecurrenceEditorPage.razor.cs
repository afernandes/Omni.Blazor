using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Inputs;

public partial class RecurrenceEditorPage
{
    private static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(
        DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")).DateTime);

    private RecurrenceRule _rule = new(Today, new(9, 0), RecurrenceFrequency.Weekly,
        TimeZoneId: "America/Sao_Paulo", WeekDays: new HashSet<DayOfWeek> { DayOfWeek.Wednesday });

    private RecurrenceRule _monthly = new(new(2027, 1, 31), new(9, 0), RecurrenceFrequency.Monthly,
        Count: 3, ExcludedDates: new HashSet<DateOnly> { new(2027, 3, 31) });

    private readonly DateTimeOffset _reference = DateTimeOffset.UtcNow;

    private const string NextCode = """
        using Omni.Blazor.Models;
        using Omni.Blazor.Utilities;

        var regra = new RecurrenceRule(new DateOnly(2026, 1, 1), new TimeOnly(9, 0),
            RecurrenceFrequency.Daily, TimeZoneId: "America/Sao_Paulo");
        var referencia = new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.FromHours(-3));

        DateTimeOffset? proxima = regra.GetNextOccurrence(referencia);
        IReadOnlyList<DateTimeOffset> proximas = regra.GetNextOccurrences(referencia, 3);
        """;

    private const string WeeklyCode = """
        @using Omni.Blazor.Components
        @using Omni.Blazor.Models

        <OmniRecurrenceEditor @bind-Value="_rule" PreviewCount="6" ShowCron="true" />

        @code {
            private RecurrenceRule _rule = new(
                DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,
                    TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")).DateTime),
                new TimeOnly(9, 0), RecurrenceFrequency.Weekly, TimeZoneId: "America/Sao_Paulo",
                WeekDays: new HashSet<DayOfWeek> { DayOfWeek.Wednesday });
        }
        """;

    private const string MonthlyCode = """
        @using Omni.Blazor.Components
        @using Omni.Blazor.Models

        <OmniRecurrenceEditor @bind-Value="_monthly" />

        @code {
            private RecurrenceRule _monthly = new(new(2027, 1, 31), new(9, 0),
                RecurrenceFrequency.Monthly, Count: 3,
                ExcludedDates: new HashSet<DateOnly> { new(2027, 3, 31) });
        }
        """;
}
