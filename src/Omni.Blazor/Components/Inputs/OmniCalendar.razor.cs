using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniCalendar : IAsyncDisposable
{
    [Inject] private IOmniInputsJsModule Inputs { get; set; } = default!;
    private ElementRegistration? _keys;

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
