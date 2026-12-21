using System.Globalization;

namespace Omni.Blazor.Components;

internal static class GridFillSeries
{
    internal static Func<int, string>? Create(string first, string second, CultureInfo culture)
    {
        if (decimal.TryParse(first, NumberStyles.Number, culture, out var a) &&
            decimal.TryParse(second, NumberStyles.Number, culture, out var b))
            return step => (a + step * (b - a)).ToString(culture);

        foreach (var format in new[] { "yyyy-MM-dd", "yyyy-MM", culture.DateTimeFormat.ShortDatePattern })
        {
            if (!DateOnly.TryParseExact(first, format, culture, DateTimeStyles.None, out var start) ||
                !DateOnly.TryParseExact(second, format, culture, DateTimeStyles.None, out var end)) continue;
            var months = (end.Year - start.Year) * 12 + end.Month - start.Month;
            if (months != 0 && start.AddMonths(months) == end)
                return step => start.AddMonths(checked(months * step)).ToString(format, culture);
            return step => start.AddDays(checked((end.DayNumber - start.DayNumber) * step)).ToString(format, culture);
        }

        var names = culture.DateTimeFormat.MonthNames;
        int Month(string text) => Array.FindIndex(names, 0, 12,
            name => name.Length > 0 && string.Compare(name, text, true, culture) == 0);
        int from = Month(first), to = Month(second);
        if (from >= 0 && to >= 0)
        {
            int delta = to - from;
            if (Math.Abs(delta) > 6) delta -= Math.Sign(delta) * 12;
            return step => names[((from + step * delta) % 12 + 12) % 12];
        }

        int split = first.Length;
        while (split > 0 && char.IsAsciiDigit(first[split - 1])) split--;
        if (split == 0 || split == first.Length || first.Length - split > 18 ||
            !second.StartsWith(first[..split], StringComparison.Ordinal) ||
            !long.TryParse(first.AsSpan(split), NumberStyles.None, CultureInfo.InvariantCulture, out var left) ||
            !long.TryParse(second.AsSpan(split), NumberStyles.None, CultureInfo.InvariantCulture, out var right)) return null;
        var padding = first[split] == '0' ? $"D{first.Length - split}" : "D";
        return step => first[..split] + checked(left + step * (right - left)).ToString(padding, CultureInfo.InvariantCulture);
    }
}
