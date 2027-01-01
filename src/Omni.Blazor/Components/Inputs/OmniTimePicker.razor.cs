namespace Omni.Blazor.Components;

public partial class OmniTimePicker
{
    private TimeOnly WithUnits(int hour, int minute, int second) =>
        new TimeOnly(hour, minute, second).Add(TimeSpan.FromTicks(Time.Ticks % TimeSpan.TicksPerSecond));

    private Task OnHourChangedAsync(int h)
    {
        int hour24;
        if (HourFormat == "12")
        {
            var pm = !IsAm;
            hour24 = (h % 12) + (pm ? 12 : 0);
        }
        else
        {
            hour24 = h;
        }
        return EmitAsync(WithUnits(Math.Clamp(hour24, 0, 23), Time.Minute, Time.Second));
    }

    private Task OnMinuteChangedAsync(int m)
        => EmitAsync(WithUnits(Time.Hour, Math.Clamp(m, 0, 59), Time.Second));

    private Task OnSecondChangedAsync(int s)
        => EmitAsync(WithUnits(Time.Hour, Time.Minute, Math.Clamp(s, 0, 59)));

    private Task SetAmPmAsync(bool am)
    {
        if (am == IsAm) return Task.CompletedTask;
        var newH = am ? Time.Hour - 12 : Time.Hour + 12;
        return EmitAsync(WithUnits(Math.Clamp(newH, 0, 23), Time.Minute, Time.Second));
    }

    private bool _disposed;
    private long _editVersion;

    private async Task EmitAsync(TimeOnly newTime)
    {
        if (_disposed || newTime == Time) return;
        var version = ++_editVersion;
        var context = _editContext;
        var field = _fieldId;
        var bound = _hasFieldId;
        Time = newTime;
        if (TimeChanged.HasDelegate) await TimeChanged.InvokeAsync(newTime);

        if (!_disposed && version == _editVersion && Time == newTime &&
            bound && _hasFieldId && field.Equals(_fieldId) && ReferenceEquals(context, _editContext))
        {
            context?.NotifyFieldChanged(field);
        }
    }

    public void Dispose()
    {
        _disposed = true;
        FormRegistry?.UnregisterComponent(this);
    }
}
