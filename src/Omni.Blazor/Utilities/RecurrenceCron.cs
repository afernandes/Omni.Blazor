using System.Globalization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

/// <summary>Converts the calendar pattern only. Start, zone, count, until, exclusions and DST policy are external trigger settings.</summary>
public static class RecurrenceCron
{
    private static readonly string[] DayNames = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];

    /// <summary>Formats one daily time and an optional weekday list or day of month. Returns null for unsupported patterns.</summary>
    public static string? Export(RecurrenceRule rule, CronDialect dialect)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (!Enum.IsDefined(dialect) || rule.Interval != 1 || rule.Time.Ticks % TimeSpan.TicksPerMinute != 0)
            return null;

        bool quartz = dialect == CronDialect.Quartz;
        string day = "*";
        string week = quartz ? "?" : "*";
        switch (rule.Frequency)
        {
            case RecurrenceFrequency.Weekly:
                var days = rule.WeekDays is { Count: > 0 } selected ? selected : new HashSet<DayOfWeek> { rule.Start.DayOfWeek };
                if (days.Any(value => !Enum.IsDefined(value))) return null;
                week = string.Join(",", days.Order().Select(value => DayNames[(int)value]));
                day = quartz ? "?" : "*";
                break;
            case RecurrenceFrequency.Monthly:
                day = rule.Start.Day.ToString(CultureInfo.InvariantCulture);
                break;
            case RecurrenceFrequency.Daily:
                break;
            default:
                return null;
        }

        string pattern = FormattableString.Invariant($"{rule.Time.Minute} {rule.Time.Hour} {day} * {week}");
        return quartz ? "0 " + pattern : pattern;
    }

    /// <summary>Imports a single-time calendar pattern, retaining the supplied schedule boundaries and zone.
    /// Monthly schedules advance the anchor to the first matching date on or after the supplied start.</summary>
    public static RecurrenceRule? Import(string? expression, CronDialect dialect, RecurrenceRule context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Enum.IsDefined(dialect) || string.IsNullOrWhiteSpace(expression) || expression.Length > 256) return null;
        var fields = expression.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        bool quartz = dialect == CronDialect.Quartz;
        int i = quartz ? 1 : 0;
        if (fields.Length != 5 + i || (quartz && fields[0] != "0") || fields[i + 3] != "*"
            || !Number(fields[i], 0, 59, out int minute) || !Number(fields[i + 1], 0, 23, out int hour)) return null;

        string day = fields[i + 2];
        string week = fields[i + 4];
        var rule = context with { Interval = 1, Time = new TimeOnly(hour, minute), WeekDays = null };
        if (day == "*" && week == (quartz ? "?" : "*") || quartz && day == "?" && week == "*")
            return rule with { Frequency = RecurrenceFrequency.Daily };

        if (week == (quartz ? "?" : "*") && Number(day, 1, 31, out int monthlyDay))
        {
            var anchor = rule.Start;
            while (anchor.Day != monthlyDay)
            {
                if (anchor == DateOnly.MaxValue) return null;
                anchor = anchor.AddDays(1);
            }
            return rule with { Start = anchor, Frequency = RecurrenceFrequency.Monthly };
        }

        if (day != (quartz ? "?" : "*")) return null;
        var days = new HashSet<DayOfWeek>();
        foreach (string item in week.Split(','))
        {
            var range = item.Split('-');
            int first = DayIndex(range[0], quartz);
            int last = DayIndex(range[^1], quartz);
            if (range.Length > 2 || first < 0 || last < first) return null;
            for (int value = first; value <= last; value++) days.Add((DayOfWeek)(value % 7));
        }
        return rule with { Frequency = RecurrenceFrequency.Weekly, WeekDays = days };
    }

    private static int DayIndex(string text, bool quartz)
    {
        int index = Array.FindIndex(DayNames, day => day.Equals(text, StringComparison.OrdinalIgnoreCase));
        if (index >= 0) return index;
        if (!Number(text, quartz ? 1 : 0, 7, out int numeric)) return -1;
        return quartz ? numeric - 1 : numeric;
    }

    private static bool Number(string text, int min, int max, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= min && value <= max;
}
