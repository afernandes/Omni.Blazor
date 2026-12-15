using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

public partial class PrebuiltFrame
{
    [Parameter, EditorRequired] public string Title { get; set; } = "";
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
