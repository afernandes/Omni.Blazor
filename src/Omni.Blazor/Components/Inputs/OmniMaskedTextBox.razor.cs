using System.Text;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.State;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniMaskedTextBox : IAsyncDisposable
{
    /// <summary>Mask pattern: <c>9</c> = digit, <c>A</c> = letter, <c>*</c> = alphanumeric; any other char is a literal separator. Required.</summary>
    [Parameter, EditorRequired] public string Mask { get; set; } = "";
    /// <summary>Placeholder text shown when the input is empty.</summary>
    [Parameter] public string? Placeholder { get; set; }
    /// <summary>When true, the bound Value keeps the mask separators; default false binds only the meaningful characters.</summary>
    [Parameter] public bool KeepMask { get; set; }
    /// <summary>Visual size of the input. Default <c>Md</c>.</summary>
    [Parameter] public ComponentSize Size { get; set; } = ComponentSize.Md;
    /// <summary>HTML <c>autocomplete</c> attribute for the input.</summary>
    [Parameter] public string? Autocomplete { get; set; }

    private ElementReference _input;
    private string _display = "";
    private string _inputMode = "text";

    // ParameterStates fire change handlers only on real consumer-driven changes,
    // so typing into the field doesn't re-trigger initial formatting.
    private readonly ParameterState<string?> _valueState;
    private readonly ParameterState<string> _maskState;

    public OmniMaskedTextBox()
    {
        _valueState = RegisterParameter<string?>(nameof(Value))
            .WithParameter(() => Value)
            .WithChangeHandler(_ => RebuildDisplay())
            .Attach();
        _maskState = RegisterParameter<string>(nameof(Mask))
            .WithParameter(() => Mask)
            .WithChangeHandler(_ =>
            {
                _inputMode = MaskIsAllDigits(Mask) ? "numeric" : "text";
                RebuildDisplay();
            })
            .Attach();
    }

    private void RebuildDisplay()
        => _display = FormatWithMask(Value ?? "", Mask);

    private bool? _renderedInvalid;

    private protected override bool ShouldRenderValidation()
        => GetType() != typeof(OmniMaskedTextBox) || _renderedInvalid != IsInvalid;

    private string InputCss
    {
        get
        {
            var invalid = IsInvalid;
            _renderedInvalid = invalid;
            return CssBuilder.Default("omni-input")
                .AddClass("omni-input-sm", Size == ComponentSize.Sm)
                .AddClass("omni-input-lg", Size == ComponentSize.Lg)
                .AddClass("omni-invalid", invalid)
                .AddClass(Class)
                .Build();
        }
    }

    private readonly ElementRegistration _maskRegistration = new();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender) await _maskRegistration.AttachAsync(JS, "mountMask", _input);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        Dispose();
        await _maskRegistration.DisposeAsync();
    }

    private Task OnInputAsync(string? text)
    {
        if (Disabled || ReadOnly) return Task.CompletedTask;
        // Also normalize edits received before the browser listener is ready.
        _display = FormatWithMask(text ?? string.Empty, Mask);
        return SetValueAsync(KeepMask ? _display : ExtractClean(_display, Mask));
    }

    private static string FormatWithMask(string value, string mask)
    {
        if (string.IsNullOrEmpty(mask) || string.IsNullOrEmpty(value)) return value ?? "";
        // A mask slot accepts one Unicode scalar. Browser offsets still count UTF-16 units.
        if (!Ascii.IsValid(value))
        {
            try { value = value.Normalize(NormalizationForm.FormC); }
            catch (ArgumentException) { /* EnumerateRunes replaces incomplete UTF-16 below. */ }
        }
        var output = new StringBuilder(mask.Length);
        bool letters = mask.Contains('A') || mask.Contains('*');
        bool digits = mask.Contains('9') || mask.Contains('*');
        var slots = mask.EnumerateRunes();
        var hasSlot = slots.MoveNext();
        foreach (var input in value.EnumerateRunes())
        {
            if (!hasSlot) break;
            if (!(digits && Rune.IsDigit(input)) && !(letters && Rune.IsLetter(input))) continue;
            var consumed = false;
            while (hasSlot && !IsMaskSlot(slots.Current))
            {
                var literal = slots.Current;
                AppendScalar(output, literal);
                hasSlot = slots.MoveNext();
                if (literal == input)
                {
                    consumed = true;
                    break;
                }
            }
            if (consumed || !hasSlot || !MaskSlotAccepts(slots.Current, input)) continue;
            AppendScalar(output, input);
            hasSlot = slots.MoveNext();
        }
        return output.ToString();
    }

    private static string ExtractClean(string display, string mask)
    {
        if (string.IsNullOrEmpty(mask)) return display;
        var output = new StringBuilder(display.Length);
        var slots = mask.EnumerateRunes();
        foreach (var character in display.EnumerateRunes())
        {
            if (!slots.MoveNext()) break;
            if (IsMaskSlot(slots.Current)) AppendScalar(output, character);
        }
        return output.ToString();
    }

    private static void AppendScalar(StringBuilder output, Rune value)
    {
        if (value.IsBmp) output.Append((char)value.Value);
        else output.Append(value.ToString());
    }

    private static bool IsMaskSlot(Rune slot) => slot.Value is '9' or 'A' or '*';

    private static bool MaskSlotAccepts(Rune slot, Rune input) => slot.Value switch
    {
        '9' => Rune.IsDigit(input),
        'A' => Rune.IsLetter(input),
        '*' => Rune.IsLetterOrDigit(input),
        _ => false
    };

    private static bool MaskIsAllDigits(string mask)
    {
        if (string.IsNullOrEmpty(mask)) return false;
        foreach (var c in mask) if (c == 'A' || c == '*') return false;
        return true;
    }

    /// <summary>Moves focus to the native editor after the component has rendered.</summary>
    public ValueTask FocusAsync() => _input.FocusAsync();
}
