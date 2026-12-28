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

    private string InputCss => CssBuilder.Default("omni-input")
        .AddClass("omni-input-sm", Size == ComponentSize.Sm)
        .AddClass("omni-input-lg", Size == ComponentSize.Lg)
        .AddClass("omni-invalid", IsInvalid)
        .AddClass(Class)
        .Build();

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
        var sb = new System.Text.StringBuilder(mask.Length);
        int count = 0;
        var chars = new System.Collections.Generic.List<char>(value.Length);
        foreach (var c in value)
        {
            if (MaskAcceptsAny(c, mask)) chars.Add(c);
        }
        for (int i = 0; i < mask.Length && count < chars.Count; i++)
        {
            var m = mask[i];
            if (IsMaskSlot(m))
            {
                if (MaskSlotAccepts(m, chars[count])) { sb.Append(chars[count]); count++; }
                else { count++; i--; }
            }
            else
            {
                sb.Append(m);
                if (chars[count] == m) count++;
            }
        }
        return sb.ToString();
    }

    private static string ExtractClean(string display, string mask)
    {
        if (string.IsNullOrEmpty(mask)) return display ?? "";
        var sb = new System.Text.StringBuilder(display.Length);
        for (int i = 0; i < display.Length && i < mask.Length; i++)
        {
            if (IsMaskSlot(mask[i])) sb.Append(display[i]);
        }
        return sb.ToString();
    }

    private static bool IsMaskSlot(char m) => m == '9' || m == 'A' || m == '*';
    private static bool MaskSlotAccepts(char slot, char c) => slot switch
    {
        '9' => char.IsDigit(c),
        'A' => char.IsLetter(c),
        '*' => char.IsLetterOrDigit(c),
        _ => false
    };
    private static bool MaskAcceptsAny(char c, string mask)
    {
        foreach (var m in mask) if (MaskSlotAccepts(m, c)) return true;
        return false;
    }
    private static bool MaskIsAllDigits(string mask)
    {
        if (string.IsNullOrEmpty(mask)) return false;
        foreach (var c in mask) if (c == 'A' || c == '*') return false;
        return true;
    }

    /// <summary>Moves focus to the native editor after the component has rendered.</summary>
    public ValueTask FocusAsync() => _input.FocusAsync();
}
