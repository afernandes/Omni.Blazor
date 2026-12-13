using Microsoft.AspNetCore.Components;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniCheckBox
{
    /// <summary>Text label shown next to the checkbox when no <c>ChildContent</c> is provided.</summary>
    [Parameter] public string? Label { get; set; }
    /// <summary>Custom label content; rendered instead of <see cref="Label"/> when provided.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
    /// <summary>Accessible input name used when the checkbox has no visible label.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    private string RootCss => CssBuilder.Default("omni-check")
        .AddClass(Class)
        .Build();
}
