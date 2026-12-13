using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class ShowcaseApiRow
{
    [CascadingParameter(Name = "ApiDefaultColumn")]
    private bool? TableDefaultColumn { get; set; }

    /// <summary>Parameter / event / slot name.</summary>
    [Parameter, EditorRequired] public string Name { get; set; } = "";

    /// <summary>C# type — e.g. "bool", "string?", "EventCallback&lt;T&gt;".</summary>
    [Parameter] public string? Type { get; set; }

    /// <summary>Default value. Shows "—" when empty.</summary>
    [Parameter] public string? Default { get; set; }

    /// <summary>Plain-text description.</summary>
    [Parameter] public string? Description { get; set; }

    /// <summary>Fallback for rows outside a ShowcaseApiTable.</summary>
    [Parameter] public bool ShowDefault { get; set; } = true;

    /// <summary>Rich description markup (rendered after Description text).</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
