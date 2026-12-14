using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class CommandPaletteExample
{
    private bool _open;
    private string _status = "";
    private OmniCommand[] _commands = [];

    protected override void OnInitialized() =>
        _commands = [new OmniCommand("Revisar pedido", ReviewOrderAsync)];

    private Task ReviewOrderAsync()
    {
        _status = "Pedido revisado";
        return InvokeAsync(StateHasChanged);
    }
}
