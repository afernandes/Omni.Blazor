using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private void CompleteOrder() => RecordEvent("Pedido confirmado");

    private void Archive()
    {
        if (_name == "OmniPopover" && Flag("CloseOnContentClick"))
            OpenChanged(false);

        _status = "Arquivado";
    }

    private void OpenChanged(bool open) => Update("Open", open ? "true" : "false");
}
