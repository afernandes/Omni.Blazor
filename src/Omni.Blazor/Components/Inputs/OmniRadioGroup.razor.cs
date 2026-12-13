using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniRadioGroup<TValue>
{
    /// <summary>The <c>OmniRadio</c> children that make up the group.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
    /// <summary>Layout direction of the radios. Default <c>Vertical</c>.</summary>
    [Parameter] public Orientation Orientation { get; set; } = Orientation.Vertical;

    // Every <OmniRadio> in this group renders with the same name attribute so
    // the browser enforces mutual exclusion natively. Without this, repeated
    // clicks would leave each input's DOM `.checked` property set to true and
    // multiple fills would show even though the C# Value points at just one.
    internal string GroupName { get; } = $"omni-rg-{Guid.NewGuid():N}";

    private string RootCss => CssBuilder.Default("omni-radio-group")
        .AddClass("omni-radio-group-horizontal", Orientation == Orientation.Horizontal)
        .AddClass(Class)
        .Build();

    internal bool IsSelected(TValue? value) =>
        EqualityComparer<TValue?>.Default.Equals(Value, value);

    internal Task SelectAsync(TValue? value) =>
        Disabled || ReadOnly ? Task.CompletedTask : SetValueAsync(value);
}
