using Microsoft.AspNetCore.Components;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniSwitch
{
    /// <summary>Text label shown next to the switch when no <c>ChildContent</c> is provided.</summary>
    [Parameter] public string? Label { get; set; }
    /// <summary>Custom label content; rendered instead of <see cref="Label"/> when provided.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    private string RootCss => CssBuilder.Default("omni-switch")
        .AddClass(Class)
        .Build();

    private Task OnChange(ChangeEventArgs e)
    {
        var v = e.Value is bool b && b;
        return SetValueAsync(v);
    }
}
