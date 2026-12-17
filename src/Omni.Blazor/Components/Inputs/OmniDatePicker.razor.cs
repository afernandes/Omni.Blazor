using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Omni.Blazor.Components;

public partial class OmniDatePicker<TValue>
{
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
        if (!_open || args.Key != "Escape") return;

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

    private Task HandlePopupKeyAsync(KeyboardEventArgs args) => args.Key switch
    {
        "Escape" when _open => CloseAsync(),
        "ArrowDown" when !_open => OpenAsync(),
        _ => Task.CompletedTask
    };

    private Task OnInput(string? textValue)
    {
        if (Disabled || ReadOnly) return Task.CompletedTask;
        _textValue = textValue ?? "";
        if (TryParseUserInput(_textValue, out var parsed))
        {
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
            return SetValueAsync(BuildValue());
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
        var ci = EffectiveCulture;
        if (IsTimeOnlyMode)
        {
            if (TimeOnly.TryParseExact(text, ResolvedDateFormat, ci, DateTimeStyles.None, out var t) ||
                TimeOnly.TryParse(text, ci, DateTimeStyles.None, out t))
            { parsed = t; return true; }
            return false;
        }
        // Try the exact format first (with our effective culture so "PM" parses back),
        // then fall back to a permissive parse.
        if (DateTime.TryParseExact(text, ResolvedDateFormat, ci, DateTimeStyles.None, out var exact))
        {
            parsed = exact; return true;
        }
        if (DateTime.TryParse(text, ci, DateTimeStyles.None, out var fuzzy))
        {
            parsed = fuzzy; return true;
        }
        return false;
    }

    private Task OnBlur(FocusEventArgs _)
    {
        _restoringInputFocus = false;
        _textValue = FormatValue(Value);
        return Task.CompletedTask;
    }
}
