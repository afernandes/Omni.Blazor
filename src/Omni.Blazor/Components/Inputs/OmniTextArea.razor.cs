using Microsoft.AspNetCore.Components;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniTextArea
{
    /// <summary>Placeholder text shown when the textarea is empty.</summary>
    [Parameter] public string? Placeholder { get; set; }
    /// <summary>Visible number of text rows. Default 4.</summary>
    [Parameter] public int Rows { get; set; } = 4;
    /// <summary>Maximum number of characters allowed (via <c>maxlength</c>). Default null (no limit).</summary>
    [Parameter] public int? MaxLength { get; set; }

    private ElementReference _input;

    private bool? _renderedInvalid;

    private protected override bool ShouldRenderValidation()
        => GetType() != typeof(OmniTextArea) || _renderedInvalid != IsInvalid;

    private string RootCss
    {
        get
        {
            var invalid = IsInvalid;
            _renderedInvalid = invalid;
            return CssBuilder.Default("omni-input")
                .AddClass("omni-textarea")
                .AddClass("omni-invalid", invalid)
                .AddClass(Class)
                .Build();
        }
    }

    /// <summary>Moves focus to the native editor after the component has rendered.</summary>
    public ValueTask FocusAsync() => _input.FocusAsync();
}
