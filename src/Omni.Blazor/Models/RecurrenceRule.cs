namespace Omni.Blazor.Models;

/// <summary>Civil-time recurrence. Count includes generated valid occurrences before excluded dates; null end/count is open-ended.</summary>
public sealed record RecurrenceRule(DateOnly Start, TimeOnly Time, RecurrenceFrequency Frequency = RecurrenceFrequency.Weekly,
    int Interval = 1, int? Count = null, DateOnly? Until = null, string TimeZoneId = "UTC",
    IReadOnlySet<DayOfWeek>? WeekDays = null, IReadOnlySet<DateOnly>? ExcludedDates = null);
