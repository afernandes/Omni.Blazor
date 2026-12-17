using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal static class DateSelectionRules
{
    internal static bool IsBlocked(
        DateOnly day,
        DateOnly? minimum,
        DateOnly? maximum,
        bool disableWeekends,
        Func<DateOnly, bool>? disabledDates,
        Action<DateRenderEventArgs>? dateRender = null)
    {
        if (day < minimum || day > maximum ||
            (disableWeekends && day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) ||
            disabledDates?.Invoke(day) == true)
            return true;

        if (dateRender is null) return false;
        var args = new DateRenderEventArgs
        {
            Date = day,
            IsToday = day == DateOnly.FromDateTime(DateTimeOffset.UtcNow.LocalDateTime)
        };
        dateRender(args);
        return args.Disabled;
    }
}
