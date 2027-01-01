using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Omni.Blazor.Components;

public partial class OmniDateRangePicker
{
    private bool _invalidRange;
    private bool _publishing;
    private bool _disposed;
    private bool CanEditRange => _open && !_disposed && !Disabled && !_publishing;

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
        if (!CanEditRange) return;
        var (from, to) = preset.Resolve();
        await CommitRangeAsync(from, to);
    }

    private Task CommitAsync() => CommitRangeAsync(_pendingFrom, _pendingTo);

    private async Task CommitRangeAsync(DateOnly? from, DateOnly? to)
    {
        if (!CanEditRange) return;
        _invalidRange = !CanCommit(from, to);
        if (!_invalidRange) await PublishRangeAsync(from, to, close: true);
    }

    private Task ClearAsync() =>
        CanEditRange ? PublishRangeAsync(null, null, close: false) : Task.CompletedTask;

    private async Task PublishRangeAsync(DateOnly? from, DateOnly? to, bool close)
    {
        var generation = _floatingGeneration;
        var context = FormEditContext;
        var field = _fieldId;
        var bound = _hasFieldId;
        bool IsCurrentBinding() => !_disposed && ReferenceEquals(context, FormEditContext) &&
            bound == _hasFieldId && (!bound || field.Equals(_fieldId));

        _publishing = true;
        _pendingFrom = from;
        _pendingTo = to;
        _hover = null;
        _invalidRange = false;
        try
        {
            // Finish the same pair even if the user dismisses the original popup.
            await FromChanged.InvokeAsync(from);
            if (!IsCurrentBinding()) return;
            await ToChanged.InvokeAsync(to);
            if (!IsCurrentBinding()) return;
            NotifyEditContext();
            if (close && _open && generation == _floatingGeneration)
                await CloseAndFocusAsync();
        }
        finally
        {
            _publishing = false;
        }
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
