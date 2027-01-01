using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniTextBox
{
    /// <summary>Placeholder text shown when the input is empty.</summary>
    [Parameter] public string? Placeholder { get; set; }
    /// <summary>HTML input <c>type</c> (e.g. "text", "email", "tel"). Default "text".</summary>
    [Parameter] public string Type { get; set; } = "text";
    /// <summary>HTML <c>autocomplete</c> attribute for the input.</summary>
    [Parameter] public string? Autocomplete { get; set; }
    /// <summary>Icon name rendered inside the input on the left. Default none.</summary>
    [Parameter] public string? LeadingIcon { get; set; }
    /// <summary>Icon name rendered inside the input on the right (suppressed when the clear button is shown). Default none.</summary>
    [Parameter] public string? TrailingIcon { get; set; }
    /// <summary>Visual size of the input. Default <c>Md</c>.</summary>
    [Parameter] public ComponentSize Size { get; set; } = ComponentSize.Md;
    /// <summary>Minimum length enforced via the input's <c>minlength</c> attribute. Default null (none).</summary>
    [Parameter] public int? MinLength { get; set; }
    /// <summary>Maximum length enforced via the input's <c>maxlength</c> attribute. Default null (none).</summary>
    [Parameter] public int? MaxLength { get; set; }
    /// <summary>Fires on keydown in the input (e.g. to handle Enter).</summary>
    [Parameter] public EventCallback<KeyboardEventArgs> OnKeyDown { get; set; }
    /// <summary>Fires when the input loses focus.</summary>
    [Parameter] public EventCallback<FocusEventArgs> OnBlur { get; set; }

    /// <summary>When true, shows an "x" button to clear the value whenever it's non-empty.</summary>
    [Parameter] public bool Clearable { get; set; }

    /// <summary>When true (and MaxLength is set), shows a character counter below the field.</summary>
    [Parameter] public bool ShowCharCount { get; set; }

    /// <summary>Update Value on each input (default true). Set false to commit on Enter or blur.</summary>
    [Parameter] public bool Immediate { get; set; } = true;

    private string? _draft;
    private string? DisplayValue => _draft ?? Value;
    private int CharCount => DisplayValue?.Length ?? 0;
    private bool ShowClearButton => Clearable && !Disabled && !ReadOnly && !string.IsNullOrEmpty(DisplayValue);
    // Keep the input in the same subtree when the first character reveals the clear action.
    private bool HasGroupAffix => HasIcon || Clearable;
    private bool HasIcon => !string.IsNullOrEmpty(LeadingIcon) || !string.IsNullOrEmpty(TrailingIcon);
    private bool SplatOnWrapper => HasIcon || (Clearable && !Immediate);

    // When the textbox renders without any affix, the <input> itself is the
    // consumer-visible root — so Class is appended here. When wrapped in the
    // group, Class is appended to the outer <div>.
    private bool? _renderedInvalid;

    private protected override bool ShouldRenderValidation()
        => GetType() != typeof(OmniTextBox) || _renderedInvalid != IsInvalid;

    private string BuildInputCss()
    {
        bool invalid = IsInvalid;
        _renderedInvalid = invalid;
        return CssBuilder.Default("omni-input")
            .AddClass("omni-input-sm", Size == ComponentSize.Sm)
            .AddClass("omni-input-lg", Size == ComponentSize.Lg)
            .AddClass("omni-invalid", invalid)
            .AddClass(Class, !HasGroupAffix)
            .Build();
    }

    private string GroupCss
    {
        get
        {
            // Pad left when there's a leading icon; pad right when there's any trailing affix.
            var hasLeading = !string.IsNullOrEmpty(LeadingIcon);
            var hasTrailing = !string.IsNullOrEmpty(TrailingIcon) || Clearable;
            return CssBuilder.Default("omni-input-group")
                .AddClass("omni-input-group-right", !hasLeading && hasTrailing)
                .AddClass(Class)
                .Build();
        }
    }

    /// <summary>
    /// Attributes for the &lt;input&gt; itself. Unmatched attributes land on the wrapper
    /// once the field has an icon or a clear button, which puts them on the wrong node for
    /// anything the input has to own — <c>role</c>, <c>aria-activedescendant</c>,
    /// <c>inputmode</c>, <c>data-*</c> a script looks up. This always reaches the input.
    /// </summary>
    [Parameter] public IReadOnlyDictionary<string, object>? InputAttributes { get; set; }

    // Without an affix the input is the root, so it keeps taking the unmatched attributes;
    // InputAttributes is merged on top either way, and wins on a clash because it is the
    // more specific of the two.
    private IReadOnlyDictionary<string, object>? InnerAttributes
    {
        get
        {
            IReadOnlyDictionary<string, object>? splat = SplatOnWrapper ? null : Attributes;
            if (InputAttributes is null || InputAttributes.Count == 0) return splat;
            if (splat is null || splat.Count == 0) return InputAttributes;

            var merged = new Dictionary<string, object>(splat, StringComparer.Ordinal);
            foreach (var pair in InputAttributes) merged[pair.Key] = pair.Value;
            return merged;
        }
    }

    private ElementReference _inputElement;

    /// <summary>
    /// Moves focus to the input. A consumer cannot reach it on its own once the field wraps
    /// itself in an affix group, so opening a dialog on a text field had no way to put the
    /// caret where the user is about to type.
    /// </summary>
    public ValueTask FocusAsync() => _inputElement.FocusAsync();

    protected override void OnInitialized()
    {
        base.OnInitialized();
        RegisterParameter<string?>(nameof(Value))
            .WithParameter(() => Value)
            .WithChangeHandler(_ => _draft = null)
            .Attach();
        RegisterParameter<bool>(nameof(Immediate))
            .WithParameter(() => Immediate)
            .WithChangeHandler(_ => _draft = null)
            .Attach();
    }

    private EventCallback<KeyboardEventArgs> KeyHandler => Immediate
        ? OnKeyDown
        : EventCallback.Factory.Create<KeyboardEventArgs>(this, HandleKeyAsync);

    private EventCallback<FocusEventArgs> BlurHandler => Immediate
        ? OnBlur
        : EventCallback.Factory.Create<FocusEventArgs>(this, HandleBlurAsync);

    private Task OnInput(string? textValue)
    {
        if (Disabled || ReadOnly) return Task.CompletedTask;
        if (Immediate) return SetValueAsync(textValue);
        _draft = textValue ?? string.Empty;
        return Task.CompletedTask;
    }

    private async Task HandleKeyAsync(KeyboardEventArgs args)
    {
        if (args.Key == "Enter" && !args.IsComposing)
            await CommitAsync();
        await OnKeyDown.InvokeAsync(args);
    }

    private async Task HandleBlurAsync(FocusEventArgs args)
    {
        await CommitAsync();
        await OnBlur.InvokeAsync(args);
    }

    private Task CommitAsync()
    {
        var value = _draft;
        _draft = null;
        return value is null || Disabled || ReadOnly ? Task.CompletedTask : SetValueAsync(value);
    }

    private Task ClearAsync()
    {
        if (Disabled || ReadOnly) return Task.CompletedTask;
        _draft = null;
        return SetValueAsync(null);
    }
}
