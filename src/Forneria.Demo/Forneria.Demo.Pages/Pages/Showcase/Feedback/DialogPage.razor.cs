using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Feedback;

public partial class DialogPage
{
    [Inject] private DialogService Dialog { get; set; } = default!;
    [Inject] private NotificationService Toast { get; set; } = default!;

    private async Task OpenForm(MouseEventArgs _)
    {
        var result = await Dialog.OpenAsync<Pages.Cadastros.ClienteFormDialog>("Novo cliente", null,
            new DialogOptions { Width = "640px", Draggable = true, Resizable = true, Maximizable = true });
        if (result is Cliente c) Toast.Success("Salvo", c.Nome);
    }

    private async Task OpenDispatchAsync(MouseEventArgs _)
    {
        var result = await Dialog.OpenAsync<DialogDispatchEditor>("Agendar entrega",
            options: new DialogOptions { Width = "640px", Resizable = true, Maximizable = true });
        if (result is string summary) Toast.Success("Agendamento de exemplo", summary);
    }

    private async Task OpenSmall(MouseEventArgs _)
    {
        await Dialog.Alert("Modal pequeno com apenas 320px de largura.", "Compacto", new AlertOptions { Width = "320px" });
    }

    private async Task OpenStrict(MouseEventArgs _)
    {
        await Dialog.OpenAsync<Pages.Cadastros.ClienteFormDialog>("Não fecha no overlay click", null,
            new DialogOptions { Width = "560px", CloseDialogOnOverlayClick = false });
    }

    private async Task OnConfirmAsync(MouseEventArgs _)
    {
        var ok = await Dialog.Confirm("Tem certeza que deseja prosseguir?", "Confirmar");
        if (ok == true) Toast.Success("Confirmado"); else Toast.Info("Cancelado");
    }

    private async Task OnDestructiveAsync(MouseEventArgs _)
    {
        var ok = await Dialog.Confirm(
            "Excluir esse item? Esta ação não pode ser desfeita.",
            "Excluir item",
            new ConfirmOptions { OkButtonText = "Excluir", Icon = "alert-triangle" });
        if (ok == true) Toast.Info("Excluído"); else Toast.Warning("Mantido");
    }

    private async Task OnAlertInfo(MouseEventArgs _)
        => await Dialog.Alert("Seu plano atual permite 3 pontos de venda.", "Limite do plano", new AlertOptions { Icon = "info" });

    private async Task OnAlertSuccess(MouseEventArgs _)
        => await Dialog.Alert("Tudo certo! Suas alterações foram salvas.", "Sucesso", new AlertOptions { Icon = "check-circle" });

    private Task OpenSideAsync(SidePosition pos)
        => Dialog.OpenSideAsync<Pages.Cadastros.ClienteFormDialog>("Filtros avançados", null,
            new SideDialogOptions { Position = pos, Width = "420px" });

    private async Task OnStackAsync(MouseEventArgs _)
    {
        var t1 = Dialog.Alert("Este é o primeiro dialog.", "Primeiro");
        await Task.Delay(200);
        await Dialog.Alert("Este é o segundo dialog (em cima do primeiro).", "Segundo");
        await t1;
    }
}
