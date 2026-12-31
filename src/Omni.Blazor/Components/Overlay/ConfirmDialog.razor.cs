using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class ConfirmDialog
{
    [CascadingParameter] private DialogReference? Owner { get; set; }

    /// <summary>Texto da mensagem exibida no corpo da confirmação.</summary>
    [Parameter, EditorRequired] public string Message { get; set; } = "";
    /// <summary>Opções da confirmação (textos dos botões OK/Cancelar, ícone). Default <c>new ConfirmOptions()</c>.</summary>
    [Parameter] public ConfirmOptions Options { get; set; } = new();

    private Task OnOk(MouseEventArgs _) => Dialog.RequestCloseAsync(Owner, true);
    private Task OnCancel(MouseEventArgs _) => Dialog.RequestCloseAsync(Owner, false);
}
