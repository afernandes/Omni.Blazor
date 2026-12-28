using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniDatePicker<TValue> : IAsyncDisposable
{
    [Inject] private IOmniInputsJsModule Inputs { get; set; } = default!;
    private ElementRegistration? _editor;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (Inline)
        {
            await ReleaseEditorAsync();
        }
        else if (_editor is null)
        {
            _editor = new ElementRegistration();
            await _editor.AttachAsync(Inputs, "mountDateEditor", _dateInput);
        }
    }

    private ValueTask ReleaseEditorAsync()
    {
        var editor = _editor;
        _editor = null;
        return editor?.DisposeAsync() ?? ValueTask.CompletedTask;
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        Dispose();
        await ReleaseEditorAsync();
    }

    private ElementReference _dateInput;
    private bool _restoringInputFocus;

    private void HandleInputFocus()
    {
        // The focus event can arrive after the interop call completes on Blazor Server.
        if (_restoringInputFocus)
        {
            _restoringInputFocus = false;
            return;
        }

        Open();
    }

    private async Task HandleDialogKeyAsync(KeyboardEventArgs args)
    {
        if (!_open || args.IsComposing || args.Key != "Escape") return;

        await CloseAndFocusAsync();
    }

    private async Task CloseAndFocusAsync()
    {
        await CloseAsync();
        if (_open || Disabled || Inline) return;
        _restoringInputFocus = true;
        try
        {
            await _dateInput.FocusAsync(preventScroll: true);
        }
        catch (Microsoft.JSInterop.JSDisconnectedException)
        {
            _restoringInputFocus = false;
        }
    }

    private Task HandlePopupKeyAsync(KeyboardEventArgs args)
    {
        if (args.IsComposing || Disabled || ReadOnly) return Task.CompletedTask;
        if (args.Key == "ArrowDown" && !_open) return OpenAsync(focusGrid: true);
        if (args.Key is "Escape" or "Enter" && _open)
        {
            _textValue = FormatValue(Value);
            return CloseAsync();
        }
        return Task.CompletedTask;
    }

    private Task OnInput(string? textValue)
    {
        if (Disabled || ReadOnly) return Task.CompletedTask;
        _textValue = textValue ?? "";
        if (TryParseUserInput(_textValue, out var parsed))
        {
            if (parsed is DateTimeOffset instant)
            {
                var local = InDisplayZone(instant);
                var selected = DateOnly.FromDateTime(local.DateTime);
                if (DateSelectionRules.IsBlocked(selected, MinDate, MaxDate, DisableWeekends, DisabledDates, DateRender))
                    return Task.CompletedTask;
                _selected = selected;
                _time = TimeOnly.FromDateTime(local.DateTime);
                return SetValueAsync((TValue)(object)local);
            }
            if (parsed is DateTime dt)
            {
                var day = DateOnly.FromDateTime(dt);
                if (!IsTimeOnlyMode && DateSelectionRules.IsBlocked(
                    day, MinDate, MaxDate, DisableWeekends, DisabledDates, DateRender))
                    return Task.CompletedTask;

                _selected = day;
                _time = TimeOnly.FromDateTime(dt);
            }
            else if (parsed is TimeOnly time)
            {
                _time = time;
            }
            var kind = parsed is DateTime { Kind: not DateTimeKind.Unspecified } timestamp
                ? timestamp.Kind : (DateTimeKind?)null;
            return PublishEditorAsync(kind);
        }
        return Task.CompletedTask;
    }

    private bool TryParseUserInput(string text, out object? parsed)
    {
        parsed = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        // Custom parser wins.
        if (ParseInput is not null)
        {
            var custom = ParseInput(text);
            if (custom.HasValue) { parsed = custom.Value; return true; }
            return false;
        }
        // Never retry an invalid day/month using a different culture order or
        // inject the current year while the user is still typing.
        text = text.Trim();
        var ci = EffectiveCulture;
        if (IsTimeOnlyMode)
        {
            if (TimeOnly.TryParseExact(text, ResolvedDateFormat, ci, DateTimeStyles.None, out var t))
            { parsed = t; return true; }
            return false;
        }
        if (IsDateOnlyType)
        {
            if (!DateOnly.TryParseExact(text, ResolvedDateFormat, ci, DateTimeStyles.None, out var date)) return false;
            parsed = date.ToDateTime(TimeOnly.MinValue);
            return true;
        }
        if (IsOffsetType)
        {
            // RoundtripKind distinguishes a bare wall time from an explicit offset.
            if (!DateTime.TryParseExact(text, ResolvedDateFormat, ci, DateTimeStyles.RoundtripKind, out var wall))
                return false;
            if (wall.Kind == DateTimeKind.Unspecified)
            {
                parsed = wall;
                return true;
            }
            if (!DateTimeOffset.TryParseExact(text, ResolvedDateFormat, ci, DateTimeStyles.None, out var instant))
                return false;
            parsed = instant;
            return true;
        }
        // Convert an explicit offset before validating the calendar day. A bare
        // wall time stays unspecified and inherits the bound value's kind.
        var styles = Value is DateTime { Kind: DateTimeKind.Local }
            ? DateTimeStyles.None : DateTimeStyles.AdjustToUniversal;
        if (DateTime.TryParseExact(text, ResolvedDateFormat, ci, styles, out var exact))
        {
            parsed = exact; return true;
        }
        return false;
    }

    private Task OnBlur(FocusEventArgs _)
    {
        _restoringInputFocus = false;
        _textValue = FormatValue(Value);
        return Task.CompletedTask;
    }

    private static bool IsOffsetType => UnderlyingType == typeof(DateTimeOffset);

    private DateTimeOffset InDisplayZone(DateTimeOffset value) =>
        TimeZone is null ? value : TimeZoneInfo.ConvertTime(value, TimeZone);

    private void SyncEditor()
    {
        if (Value is DateTimeOffset instant)
        {
            var local = InDisplayZone(instant).DateTime;
            _selected = DateOnly.FromDateTime(local);
            _time = TimeOnly.FromDateTime(local);
        }
        else
        {
            _selected = ToDateOnly(Value);
            _time = ToTimeOnly(Value) ?? TimeOnly.MinValue;
        }
        _textValue = FormatValue(Value);
    }

    private Task PublishEditorAsync(DateTimeKind? inputKind = null)
    {
        if (Disabled || ReadOnly) return Task.CompletedTask;
        if (IsTimeOnlyType) return SetValueAsync((TValue)(object)_time);
        if (_selected is null && !IsTimeOnlyMode) return Task.CompletedTask;
        var day = _selected ?? DateOnly.FromDateTime(InDisplayZone(DateTimeOffset.UtcNow).DateTime);
        if (IsDateOnlyType) return SetValueAsync((TValue)(object)day);
        if (IsDateTimeType)
        {
            var kind = inputKind ?? (Value is DateTime current ? current.Kind : DateTimeKind.Unspecified);
            return SetValueAsync((TValue)(object)day.ToDateTime(_time, kind));
        }
        if (!IsOffsetType) return Task.CompletedTask;

        var wall = day.ToDateTime(_time);
        if (TimeZone is not null && (TimeZone.IsInvalidTime(wall) || TimeZone.IsAmbiguousTime(wall)))
        {
            SyncEditor();
            return Task.CompletedTask;
        }
        var offset = TimeZone?.GetUtcOffset(wall) ?? (Value is DateTimeOffset prior ? prior.Offset : TimeSpan.Zero);
        var ticks = wall.Ticks - offset.Ticks;
        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
        {
            SyncEditor();
            return Task.CompletedTask;
        }
        return SetValueAsync((TValue)(object)new DateTimeOffset(wall, offset));
    }
}
