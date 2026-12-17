using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Omni.Blazor.Components;

public partial class OmniDateRangePicker
{
    private bool _invalidRange;

    private void OnLeftMonthChanged(DateOnly value)
    {
        _leftMonth = new DateOnly(value.Year, value.Month, 1);
        if (_leftMonth is { Year: 9999, Month: 12 }) _leftMonth = _leftMonth.AddMonths(-1);
        _rightMonth = _leftMonth.AddMonths(1);
    }

    private void OnRightMonthChanged(DateOnly value)
    {
        _rightMonth = new DateOnly(value.Year, value.Month, 1);
        if (_rightMonth == DateOnly.MinValue) _rightMonth = _rightMonth.AddMonths(1);
        _leftMonth = _rightMonth.AddMonths(-1);
    }

    private bool CanCommit(DateOnly? from, DateOnly? to) =>
        from is { } start && to is { } end && start <= end &&
        !IsBlocked(start) && (start == end || !IsBlocked(end));

    private bool IsBlocked(DateOnly day) =>
        DateSelectionRules.IsBlocked(day, MinDate, MaxDate, DisableWeekends, DisabledDates, DateRender);

    private async Task ApplyPresetAsync(DateRangePreset preset)
    {
        if (Disabled) return;
        var (from, to) = preset.Resolve();
        await CommitRangeAsync(from, to);
    }

    private Task CommitAsync() => CommitRangeAsync(_pendingFrom, _pendingTo);

    private async Task CommitRangeAsync(DateOnly? from, DateOnly? to)
    {
        if (Disabled) return;
        _invalidRange = !CanCommit(from, to);
        if (_invalidRange) return;

        _pendingFrom = from;
        _pendingTo = to;
        if (FromChanged.HasDelegate) await FromChanged.InvokeAsync(from);
        if (ToChanged.HasDelegate) await ToChanged.InvokeAsync(to);
        NotifyEditContext();
        await CloseAndFocusAsync();
    }

    private Task HandlePopupKeyAsync(KeyboardEventArgs args) =>
        _open && args.Key == "Escape" ? CloseAndFocusAsync() : Task.CompletedTask;

    private ElementReference _trigger;

    private async Task CloseAndFocusAsync()
    {
        await CloseAsync();
        if (_open || Disabled) return;
        try { await _trigger.FocusAsync(preventScroll: true); }
        catch (Microsoft.JSInterop.JSDisconnectedException) { }
    }
}
