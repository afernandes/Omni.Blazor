using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

/// <summary>Civil-date recurrence expansion. Invalid DST times are skipped; ambiguous times use the earliest UTC instant.</summary>
public static class RecurrenceCalculator
{
    /// <summary>Returns at most maximum UTC occurrences from the rule start, scanning at most scanDays civil dates.</summary>
    public static RecurrencePreview Preview(RecurrenceRule rule, int maximum = 10, int scanDays = 36_600)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (maximum is < 1 or > 256) throw new ArgumentOutOfRangeException(nameof(maximum));
        if (scanDays is < 1 or > 366_000) throw new ArgumentOutOfRangeException(nameof(scanDays));

        int lastDay = Math.Min(rule.Start.DayNumber + scanDays - 1, DateOnly.MaxValue.DayNumber);
        return Expand(rule, null, maximum, lastDay);
    }

    /// <summary>Returns the first UTC occurrence strictly after the specified instant, or null if the series is exhausted.</summary>
    public static DateTimeOffset? GetNextOccurrence(this RecurrenceRule rule, DateTimeOffset after)
    {
        var dates = rule.GetNextOccurrences(after, 1);
        return dates.Count == 0 ? null : dates[0];
    }

    /// <summary>Returns up to count UTC occurrences strictly after the specified instant, in chronological order.
    /// Count must be positive. Earlier occurrences still consume the rule's lifetime count, including excluded dates.</summary>
    public static IReadOnlyList<DateTimeOffset> GetNextOccurrences(this RecurrenceRule rule, DateTimeOffset after, int count)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        return Expand(rule, after, count, DateOnly.MaxValue.DayNumber).Occurrences;
    }

    private static RecurrencePreview Expand(RecurrenceRule rule, DateTimeOffset? after, int maximum, int lastDay)
    {
        if (rule.Interval is < 1 or > 3650 || rule.Count is <= 0 || rule.Until < rule.Start || !Enum.IsDefined(rule.Frequency))
            throw new ArgumentException("Invalid recurrence limits.", nameof(rule));
        if (rule.WeekDays?.Any(day => !Enum.IsDefined(day)) == true || rule.ExcludedDates?.Count > 256)
            throw new ArgumentException("Invalid recurrence day selection.", nameof(rule));

        var zone = TimeZoneInfo.FindSystemTimeZoneById(rule.TimeZoneId);
        int end = Math.Min(lastDay, (rule.Until ?? DateOnly.MaxValue).DayNumber);
        int first = rule.Start.DayNumber;
        if (after is { } reference)
        {
            // UTC offsets are less than one day. Keep the preceding civil date for negative offsets.
            int earliestDay = DateOnly.FromDateTime(reference.UtcDateTime).DayNumber - 1;
            if (earliestDay > end || reference == DateTimeOffset.MaxValue) return new([], false);
            if (rule.Count is null) first = Math.Max(first, earliestDay);
        }

        var dates = new List<DateTimeOffset>();
        int generated = 0;
        foreach (var date in CandidateDates(rule, first, end))
        {
            var local = date.ToDateTime(rule.Time, DateTimeKind.Unspecified);
            if (zone.IsInvalidTime(local)) continue;
            var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
            long ticks = local.Ticks - offset.Ticks;
            if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks) continue;
            var utc = new DateTimeOffset(ticks, TimeSpan.Zero);
            generated++;
            if ((!after.HasValue || utc > after.Value) && rule.ExcludedDates?.Contains(date) != true)
            {
                dates.Add(utc);
                if (dates.Count == maximum) return new(dates, false);
            }
            if (generated == rule.Count) return new(dates, false);
        }

        return new(dates, lastDay < (rule.Until ?? DateOnly.MaxValue).DayNumber);
    }

    private static IEnumerable<DateOnly> CandidateDates(RecurrenceRule rule, int first, int end)
    {
        if (first > end) yield break;
        if (rule.Frequency == RecurrenceFrequency.Monthly)
        {
            int anchor = (rule.Start.Year - 1) * 12 + rule.Start.Month - 1;
            var from = DateOnly.FromDayNumber(first);
            var until = DateOnly.FromDayNumber(end);
            int firstMonth = (from.Year - 1) * 12 + from.Month - 1;
            int endMonth = (until.Year - 1) * 12 + until.Month - 1;
            for (int index = Align(firstMonth, anchor, rule.Interval); index <= endMonth; index += rule.Interval)
            {
                int year = index / 12 + 1;
                int month = index % 12 + 1;
                if (rule.Start.Day > DateTime.DaysInMonth(year, month)) continue;
                var date = new DateOnly(year, month, rule.Start.Day);
                if (date.DayNumber >= first && date.DayNumber <= end) yield return date;
            }
            yield break;
        }

        if (rule.Frequency == RecurrenceFrequency.Daily)
        {
            for (int day = Align(first, rule.Start.DayNumber, rule.Interval); day <= end; day += rule.Interval)
                yield return DateOnly.FromDayNumber(day);
            yield break;
        }

        // Day zero is Monday. Intervals count calendar weeks, including the partial initial week.
        int firstWeek = first / 7;
        for (int week = Align(firstWeek, rule.Start.DayNumber / 7, rule.Interval); week <= end / 7; week += rule.Interval)
        {
            for (int day = Math.Max(first, week * 7); day <= Math.Min(end, week * 7 + 6); day++)
            {
                var date = DateOnly.FromDayNumber(day);
                if (rule.WeekDays is { Count: > 0 } days ? days.Contains(date.DayOfWeek) : date.DayOfWeek == rule.Start.DayOfWeek)
                    yield return date;
            }
        }
    }

    private static int Align(int first, int anchor, int interval)
    {
        int remainder = (first - anchor) % interval;
        return remainder == 0 ? first : first + interval - remainder;
    }
}
