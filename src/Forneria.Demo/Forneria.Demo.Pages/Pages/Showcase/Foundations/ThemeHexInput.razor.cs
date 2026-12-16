using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class ThemeHexInput
{
    [Parameter, EditorRequired] public string Value { get; set; } = "";
    [Parameter] public EventCallback<string> ValueChanged { get; set; }

    private string _draft = "";
    private string? _previous;

    protected override void OnParametersSet()
    {
        if (_previous == Value) return;
        _previous = _draft = Value;
    }

    private async Task CommitAsync()
    {
        if (_draft == Value) return;
        var candidate = _draft;
        _draft = Value;
        await ValueChanged.InvokeAsync(candidate);
    }
}
