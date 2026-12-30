using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class AlertDialog
{
    [CascadingParameter] private DialogReference? Owner { get; set; }

    /// <summary>Texto da mensagem exibida no corpo do alerta.</summary>
    [Parameter, EditorRequired] public string Message { get; set; } = "";
    /// <summary>Opções do alerta (texto do botão OK, ícone). Default <c>new AlertOptions()</c>.</summary>
    [Parameter] public AlertOptions Options { get; set; } = new();

    private Task OnOk(MouseEventArgs _) => Dialog.RequestCloseAsync(Owner, true);
}
