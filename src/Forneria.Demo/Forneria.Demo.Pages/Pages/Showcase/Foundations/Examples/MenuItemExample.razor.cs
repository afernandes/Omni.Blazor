using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class MenuItemExample
{
    [Inject] private DialogService Dialogs { get; set; } = default!;
    private string _status = "";

    private async Task ConfirmArchive()
    {
        var accepted = await Dialogs.Confirm("Arquivar este pedido?", "Confirmar arquivamento",
            new ConfirmOptions { OkButtonText = "Arquivar pedido" });
        _status = accepted == true ? "Pedido arquivado" : "Operação cancelada";
    }
}
