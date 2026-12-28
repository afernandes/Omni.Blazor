using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.Showcase.Inputs;

public partial class VirtualKeyboardGridEditor : IDisposable
{
    [Parameter, EditorRequired] public string Initial { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;

    public string? Draft { get; private set; }

    protected override void OnInitialized() => Draft = Initial;

    public void Dispose() => Draft = null;
}
