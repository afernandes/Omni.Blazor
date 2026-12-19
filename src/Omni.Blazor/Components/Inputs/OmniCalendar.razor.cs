using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniCalendar : IAsyncDisposable
{
    [Inject] private IOmniInputsJsModule Inputs { get; set; } = default!;
    private ElementRegistration? _keys;
    private readonly string _dayDescriptionId = $"omni-calendar-description-{Guid.NewGuid():N}";

    private static bool IsValidDay(int number) => number >= 0 && number <= DateOnly.MaxValue.DayNumber;

    private static DateOnly? MoveDays(DateOnly day, int delta) =>
        IsValidDay(day.DayNumber + delta) ? day.AddDays(delta) : null;

    private static bool CanMove(DateOnly day, int delta)
    {
        int monthIndex = (day.Year - 1) * 12 + day.Month - 1 + delta;
        return monthIndex is >= 0 and < 9999 * 12;
    }

    private static DateOnly? MoveMonths(DateOnly day, int delta) =>
        CanMove(day, delta) ? day.AddMonths(delta) : null;

    private bool IsChosen(DateOnly day) =>
        day == Selected || day == RangeStart ||
        (RangeStart is { } start && RangeEnd is { } end &&
         ((day >= start && day <= end) || (day >= end && day <= start)));

    private async Task SyncKeysAsync()
    {
        if (_showYears)
        {
            await ReleaseKeysAsync();
        }
        else if (_keys is null)
        {
            _keys = new ElementRegistration();
            await _keys.AttachAsync(Inputs, "mountCalendarKeys", _gridRef);
        }
    }

    private ValueTask ReleaseKeysAsync()
    {
        var keys = _keys;
        _keys = null;
        return keys?.DisposeAsync() ?? ValueTask.CompletedTask;
    }

    private async Task OnDayEnter(DateOnly day, string? tooltipText, MouseEventArgs e)
    {
        // Range hover preview lives in the parent (DateRangePicker); the
        // tooltip is purely a calendar-local concern.
        if (!string.IsNullOrEmpty(tooltipText))
            Tooltip.OpenFor(this, e.ClientX, e.ClientY, tooltipText);
        else
            Tooltip.CloseFor(this);
        if (OnDayHover.HasDelegate) await OnDayHover.InvokeAsync(day);
    }

    private void OnDayLeave() => Tooltip.CloseFor(this);

    private async Task OnGridLeave()
    {
        Tooltip.CloseFor(this);
        if (OnDayHover.HasDelegate) await OnDayHover.InvokeAsync(null);
    }

    public ValueTask DisposeAsync()
    {
        Tooltip.CloseFor(this);
        return ReleaseKeysAsync();
    }
}
