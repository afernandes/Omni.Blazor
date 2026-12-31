using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Feedback;

public partial class ContextMenuPage
{
    [Inject] private ContextMenuService Menu { get; set; } = default!;
    [Inject] private NotificationService Toast { get; set; } = default!;

    private static readonly (string Nome, string Email)[] items =
    [
        ("Marina Costa", "marina@forno.com.br"),
        ("Lucas P.", "lucas@forno.com.br"),
        ("Beatriz M.", "beatriz@forno.com.br")
    ];

    private void OpenMenu(MouseEventArgs e, (string Nome, string Email) item)
    {
        Menu.OpenAnchored(e, new[]
        {
            new ContextMenuItem { Text = "Abrir",     Icon = "external-link", OnClick = () => { Toast.Info($"Abrindo {item.Nome}"); return Task.CompletedTask; } },
            new ContextMenuItem { Text = "Duplicar",  Icon = "copy",          Shortcut = "⌘D",
                                   OnClick = () => { Toast.Success("Duplicado", item.Nome); return Task.CompletedTask; } },
            new ContextMenuItem { Text = "Renomear",  Icon = "edit",
                                   OnClick = () => { Toast.Info("Renomeando..."); return Task.CompletedTask; } },
            new ContextMenuItem
            {
                Text = "Compartilhar",
                Children =
                [
                    new ContextMenuItem { Text = "Enviar por SMS", Disabled = true },
                    new ContextMenuItem
                    {
                        Text = "Preparar e-mail",
                        OnClick = () =>
                        {
                            Toast.Info("Destinatário", item.Email);
                            return Task.CompletedTask;
                        }
                    }
                ]
            },
            ContextMenuItem.Separator(),
            new ContextMenuItem { Text = "Excluir",   Icon = "trash", IsDanger = true,
                                   OnClick = () => { Toast.Warning("Excluído", item.Nome); return Task.CompletedTask; } },
        });
    }

    private void OpenRightClick(MouseEventArgs e)
    {
        Menu.Open(e, new[]
        {
            new ContextMenuItem { Text = "Atualizar",   Icon = "refresh",  Shortcut = "⌘R",   OnClick = () => Task.CompletedTask },
            new ContextMenuItem { Text = "Inspecionar", Icon = "settings", Shortcut = "F12",  OnClick = () => Task.CompletedTask },
            ContextMenuItem.Separator(),
            new ContextMenuItem { Text = "Copiar link", Icon = "copy",     OnClick = () => Task.CompletedTask },
        });
    }

    private void OpenTransfer(MouseEventArgs args) =>
        Menu.OpenAnchored(args, [new ContextMenuItem { Text = "Filiais", LoadChildrenAsync = LoadBranchesAsync }]);

    private async Task<IReadOnlyList<ContextMenuItem>> LoadBranchesAsync(CancellationToken token)
    {
        await Task.Delay(250, token);
        return Enumerable.Range(1, 20).Select(number => new ContextMenuItem
        {
            Text = $"Filial {number:00}",
            OnClick = () =>
            {
                Toast.Info($"Filial {number:00} selecionada");
                return Task.CompletedTask;
            }
        }).ToArray();
    }
}
