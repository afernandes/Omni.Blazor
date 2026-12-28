using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.State;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniNumeric<TValue>
{
    /// <summary>When true, publish valid in-range input while typing. Clamp and format only on commit. Default false.</summary>
    [Parameter] public bool Immediate { get; set; }

    /// <summary>Placeholder text shown when the input is empty.</summary>
    [Parameter] public string? Placeholder { get; set; }
    /// <summary>Text rendered before the input (e.g. "R$"). Default none.</summary>
    [Parameter] public string? Prefix { get; set; }
    /// <summary>Text rendered after the input (e.g. "%", "kg"). Default none.</summary>
    [Parameter] public string? Suffix { get; set; }

    /// <summary>Minimum allowed value; entries below it are clamped. Default null (no minimum).</summary>
    [Parameter] public decimal? Min { get; set; }
    /// <summary>Maximum allowed value; entries above it are clamped. Default null (no maximum).</summary>
    [Parameter] public decimal? Max { get; set; }
    /// <summary>Increment applied by the spin buttons and ArrowUp/ArrowDown. Default 1.</summary>
    [Parameter] public decimal Step { get; set; } = 1;

    /// <summary>Number of decimal places shown when the input loses focus. Default = inferred from TValue.</summary>
    [Parameter] public int? Decimals { get; set; }

    /// <summary>
    /// When true, typed digits are treated as a fixed-scale number and the
    /// culture-specific decimal separator is inserted automatically. For
    /// example, with <c>Decimals="2"</c>, typing <c>1234</c> produces
    /// <c>12,34</c> in <c>pt-BR</c>. Default false.
    /// </summary>
    [Parameter] public bool AutoDecimalSeparator { get; set; }

    /// <summary>
    /// Custom <c>ToString</c> format for the display value (e.g. <c>"00"</c> for
    /// 2-digit zero-padded, <c>"0,000"</c> for thousands grouping). When set,
    /// wins over the default <c>"N{Decimals}"</c>.
    /// </summary>
    [Parameter] public string? Format { get; set; }

    /// <summary>
    /// When true, stepping past <see cref="Max"/> wraps to <see cref="Min"/>
    /// and vice versa. Useful for cyclical inputs (hours, minutes, day of
    /// week). Requires both <see cref="Min"/> and <see cref="Max"/> to be set.
    /// </summary>
    [Parameter] public bool Wrap { get; set; }

    /// <summary>Show the up/down stepper buttons. Default true (hidden when ReadOnly).</summary>
    [Parameter] public bool ShowSpinButtons { get; set; } = true;
    /// <summary>Visual size of the input. Default <c>Md</c>.</summary>
    [Parameter] public ComponentSize Size { get; set; } = ComponentSize.Md;

    private ElementReference _input;
    // Only external changes and explicit step commands own the rendered attribute.
    private string _displayValue = "";
    private bool _jsAttached;
    private (string Input, string Point, string Group, decimal? Min, decimal? Max, bool Fixed, int Scale) _attachedOptions;
    private int[] _attachedGroupSizes = [];
    private int _attachmentRevision;
    private bool _disposed;

    // ParameterState fires only on consumer-driven changes, so blur reformat /
    // step / Enter mutations don't trigger an extra reformat that would race
    // the user's caret.
    private readonly ParameterState<TValue?> _valueState;

    public OmniNumeric()
    {
        RegisterParameter<(bool Disabled, bool ReadOnly)>("Editability")
            .WithParameter(() => (Disabled, ReadOnly))
            .WithChangeHandler(() => { _editRevision++; })
            .Attach();

        RegisterParameter<(int Scale, string? Format, System.Globalization.CultureInfo Culture)>("DisplayFormat")
            .WithParameter(() => (EffectiveDecimals, Format, Culture))
            .WithChangeHandler(() =>
            {
                _editRevision++;
                _displayValue = FormatDisplay(Value);
            })
            .Attach();

        _valueState = RegisterParameter<TValue?>(nameof(Value))
            .WithParameter(() => Value)
            .WithChangeHandler(async args =>
            {
                // A binding echo must not reformat the edit or move the caret.
                if (_hasPublished && EqualityComparer<TValue?>.Default.Equals(_published, args.Value))
                    return;

                _editRevision++;
                var display = FormatDisplay(args.Value);
                // A parent can reset to the last rendered value after a local commit.
                // In that case the renderer has no attribute diff to apply.
                var restore = _hasPublished && display == _displayValue;
                _hasPublished = false;
                _displayValue = display;
                if (restore && _jsAttached) await ForceInputValueAsync(display);
            })
            .Attach();
    }

    private System.Globalization.CultureInfo Culture => FormattingCulture;

    private string JsDecimalSeparator =>
        Culture.NumberFormat.NumberDecimalSeparator.Replace("\\", "\\\\").Replace("'", "\\'");

    private bool IsIntegerType
    {
        get
        {
            var t = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);
            return Type.GetTypeCode(t) switch
            {
                TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16
                    or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 => true,
                _ => false
            };
        }
    }

    private string RootCss => CssBuilder.Default("omni-numeric")
        .AddClass("omni-numeric-sm", Size == ComponentSize.Sm)
        .AddClass("omni-numeric-lg", Size == ComponentSize.Lg)
        .AddClass("omni-invalid", IsInvalid)
        .AddClass("omni-numeric-disabled", Disabled)
        .AddClass(Class)
        .Build();

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (AutoDecimalSeparator && Decimals < 0)
            throw new InvalidOperationException(
                $"{nameof(Decimals)} must be zero or greater when {nameof(AutoDecimalSeparator)} is enabled.");
        if (AutoDecimalSeparator && IsIntegerType && EffectiveDecimals > 0)
            throw new InvalidOperationException(
                $"{nameof(AutoDecimalSeparator)} with decimal places requires a non-integer TValue.");
    }

    private int EffectiveDecimals
    {
        get
        {
            if (Decimals.HasValue) return Decimals.Value;
            return IsIntegerType ? 0 : 2;
        }
    }

    private string FormatDisplay(TValue? value)
    {
        if (value is null) return "";
        try
        {
            var dec = Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
            // Custom Format wins (e.g. "00" for zero-padded clock fields).
            if (!string.IsNullOrEmpty(Format)) return dec.ToString(Format, Culture);
            var scale = EffectiveDecimals;
            if (scale is >= 0 and <= 28)
                dec = decimal.Round(dec, scale, MidpointRounding.ToEven);
            return dec.ToString("N" + scale, Culture);
        }
        catch { return value.ToString() ?? ""; }
    }

    private int _editRevision;
    private bool _hasPublished;
    private TValue? _published;

    private EventCallback<ChangeEventArgs> InputHandler => Immediate
        ? EventCallback.Factory.Create<ChangeEventArgs>(this, OnInputAsync)
        : default;

    private Task OnInputAsync(ChangeEventArgs e)
    {
        _editRevision++;
        if (!Immediate || Disabled || ReadOnly || !TryParse(e.Value?.ToString() ?? "", out var parsed))
            return Task.CompletedTask;

        if (parsed is not null)
        {
            var number = Convert.ToDecimal(parsed, System.Globalization.CultureInfo.InvariantCulture);
            if (number < Min || number > Max)
                return Task.CompletedTask;
        }

        _hasPublished = true;
        _published = parsed;
        return SetValueAsync(parsed);
    }

    private async Task OnChangeAsync(ChangeEventArgs e)
    {
        if (Disabled || ReadOnly) return;
        var revision = ++_editRevision;
        var raw = e.Value?.ToString() ?? "";
        var next = Value;
        if (TryParse(raw, out var parsed))
        {
            next = Clamp(parsed);
            _hasPublished = true;
            _published = next;
            await SetValueAsync(next);
        }

        // Do not change the rendered value attribute for a local edit. A delayed
        // Blazor render would otherwise bypass the conditional DOM write below.
        if (revision != _editRevision) return;
        var formatted = FormatDisplay(next);
        if (raw == formatted) return;
        try { await JS.InvokeVoidAsync("numericCommit", _input, raw, formatted); }
        catch (JSDisconnectedException) { }
        catch (ObjectDisposedException) { }
    }

    private async Task OnKeyDownAsync(KeyboardEventArgs e)
    {
        if (Disabled || ReadOnly || e.IsComposing) return;
        if (e.Key == "ArrowUp") { await StepAsync(+1); }
        else if (e.Key == "ArrowDown") { await StepAsync(-1); }
        else if (e.Key == "Enter")
        {
            // Commit the pending edit by re-parsing the current DOM value.
            try
            {
                var revision = ++_editRevision;
                var raw = await JS.InvokeAsync<string>("getInputValue", _input);
                if (revision != _editRevision) return;
                await OnChangeAsync(new ChangeEventArgs { Value = raw });
            }
            catch (JSDisconnectedException) { }
            catch (ObjectDisposedException) when (_disposed) { }
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (_disposed) return;

        // Reattaching on a binding echo would discard pending composition and undo.
        var format = Culture.NumberFormat;
        var options = (_input.Id, JsDecimalSeparator, format.NumberGroupSeparator,
            Min, Max, AutoDecimalSeparator, EffectiveDecimals);
        var sizes = format.NumberGroupSizes;
        if (_jsAttached && _attachedOptions == options && _attachedGroupSizes.SequenceEqual(sizes)) return;

        var revision = ++_attachmentRevision;
        _jsAttached = false;
        try
        {
            await JS.InvokeVoidAsync(
                "numericAttach",
                _input,
                IsIntegerType,
                JsDecimalSeparator,
                Min,
                Max,
                AutoDecimalSeparator,
                EffectiveDecimals,
                format.NumberGroupSeparator,
                sizes);
            if (_disposed)
            {
                await JS.InvokeVoidAsync("numericDetach", _input);
                return;
            }
            if (revision != _attachmentRevision) return;
            _attachedOptions = options;
            _attachedGroupSizes = sizes;
            _jsAttached = true;
        }
        catch (Exception exception) when (exception is InvalidOperationException
            or JSDisconnectedException
            or OperationCanceledException
            or ObjectDisposedException)
        {
            // Static SSR, an interrupted interactive handoff, or a disposed
            // circuit. A later interactive render can retry the attachment.
            if (revision == _attachmentRevision) _jsAttached = false;
        }
    }

    private async Task StepAsync(int sign)
    {
        if (Disabled || ReadOnly) return;
        decimal current = 0;
        if (Value is not null)
        {
            try { current = Convert.ToDecimal(Value, System.Globalization.CultureInfo.InvariantCulture); }
            catch (OverflowException) { return; }
        }
        TValue? next;
        try
        {
            var raw = current + sign * Step;
            if (Wrap && Min is { } min && Max is { } max)
            {
                if (raw > max) raw = min;
                else if (raw < min) raw = max;
            }
            else
            {
                if (Min.HasValue && raw < Min.Value) raw = Min.Value;
                if (Max.HasValue && raw > Max.Value) raw = Max.Value;
            }
            if (IsIntegerType && decimal.Truncate(raw) != raw) return;
            next = ConvertToT(raw);
        }
        catch (OverflowException)
        {
            // A step outside the representable range must leave the model unchanged.
            return;
        }
        var revision = ++_editRevision;
        _hasPublished = true;
        _published = next;
        _displayValue = FormatDisplay(next);
        await SetValueAsync(next);
        if (revision == _editRevision) await ForceInputValueAsync(_displayValue);
    }

    private async Task ForceInputValueAsync(string value)
    {
        // Explicit resets and step commands also replace uncommitted text.
        try { await JS.InvokeVoidAsync("setInputValue", _input, value); }
        catch { }
    }

    private bool TryParse(string text, out TValue? value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return Nullable.GetUnderlyingType(typeof(TValue)) is not null;
        }

        var format = Culture.NumberFormat;
        var raw = text.Trim();
        if (HasValidGroups(raw, format)
            && decimal.TryParse(raw, System.Globalization.NumberStyles.Currency, format, out var dec))
        {
            if (IsIntegerType && decimal.Truncate(dec) != dec)
                return false;
            try
            {
                value = ConvertToT(dec);
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }
        return false;
    }

    // Decimal.TryParse accepts misplaced thousands separators. Validate groups
    // from the least significant end, including variable sizes such as 12,34,567.
    private static bool HasValidGroups(string raw, System.Globalization.NumberFormatInfo format)
    {
        var currency = format.CurrencySymbol.Length > 0 && raw.Contains(format.CurrencySymbol, StringComparison.Ordinal);
        var group = currency ? format.CurrencyGroupSeparator : format.NumberGroupSeparator;
        var point = currency ? format.CurrencyDecimalSeparator : format.NumberDecimalSeparator;
        if (group.Length == 0 || group == point)
            return true;

        // .NET also accepts an ordinary space for a non-breaking group separator.
        if (group is "\u00a0" or "\u202f")
            raw = raw.Replace(" ", group, StringComparison.Ordinal);
        if (!raw.Contains(group, StringComparison.Ordinal))
            return true;

        // Walk the integer part in place. Splitting it allocates a string per group.
        var number = raw.AsSpan();
        var separator = number.IndexOf(point, StringComparison.Ordinal);
        if (separator >= 0)
        {
            if (number[separator..].Contains(group, StringComparison.Ordinal)) return false;
            number = number[..separator];
        }

        while (!number.IsEmpty && !char.IsAsciiDigit(number[0])) number = number[1..];
        while (!number.IsEmpty && !char.IsAsciiDigit(number[^1]))
        {
            if (number.EndsWith(group, StringComparison.Ordinal)) return false;
            number = number[..^1];
        }
        if (number.IsEmpty) return false;

        var sizes = currency ? format.CurrencyGroupSizes : format.NumberGroupSizes;
        if (sizes.Length == 0) return false;
        var position = 0;
        while (true)
        {
            var size = sizes[Math.Min(position, sizes.Length - 1)];
            var index = number.LastIndexOf(group, StringComparison.Ordinal);
            if (index < 0) return !number.IsEmpty && (size == 0 || number.Length <= size);
            if (size == 0 || number.Length - index - group.Length != size) return false;
            number = number[..index];
            position++;
        }
    }

    private TValue? ConvertToT(decimal value)
    {
        var target = Nullable.GetUnderlyingType(typeof(TValue)) ?? typeof(TValue);
        return (TValue?)Convert.ChangeType(value, target, System.Globalization.CultureInfo.InvariantCulture);
    }

    private TValue? Clamp(TValue? value)
    {
        if (value is null) return value;
        try
        {
            var dec = Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
            if (Min.HasValue && dec < Min.Value) dec = Min.Value;
            if (Max.HasValue && dec > Max.Value) dec = Max.Value;
            if (IsIntegerType && decimal.Truncate(dec) != dec) return Value;
            return ConvertToT(dec);
        }
        catch { return value; }
    }

    public override void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _editRevision++;
        base.Dispose();
        if (!_jsAttached) return;

        TaskObserver.Observe(
            JS.InvokeVoidAsync("numericDetach", _input),
            operation: "OmniNumeric.Dispose");
        _jsAttached = false;
    }

    /// <summary>Moves focus to the native editor after the component has rendered.</summary>
    public ValueTask FocusAsync() => _input.FocusAsync();
}
