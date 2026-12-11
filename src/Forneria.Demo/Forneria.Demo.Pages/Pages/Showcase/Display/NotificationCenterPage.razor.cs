using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;

namespace Forneria.Demo.Pages.Pages.Showcase.Display;

public partial class NotificationCenterPage
{
    private readonly CaixaNotificacoesDemo _cronologica = new();
    private readonly CaixaNotificacoesDemo _agrupada = new();
    private OmniNotificationCenter? _central;

    private readonly CaixaNotificacoesDemo _cabecalho = new();
    private bool _sinoAberto;
    private OmniButton? _botaoSino;

    private async Task RestaurarFocoSinoAsync()
    {
        if (!_sinoAberto && _botaoSino is not null)
            await _botaoSino.Element.FocusAsync(preventScroll: true);
    }

    private string RotuloSino => _cabecalho.NaoLidas switch
    {
        0 => "Notificações, todas lidas",
        1 => "Notificações, uma não lida",
        var total => $"Notificações, {total} não lidas"
    };

    private async ValueTask LerPeloSinoAsync(IReadOnlyList<string> ids, CancellationToken token)
    {
        await _cabecalho.LerAsync(ids, token);
        await InvokeAsync(StateHasChanged);
    }

    private const string CodigoSino = """
        <OmniAppBar Fixed="false" Elevated="false">
            <div class="notification-header">
                <strong>Central de operações</strong>
                <OmniPopover @bind-Open="_sinoAberto" @bind-Open:after="RestaurarFocoSinoAsync" AlignEnd="true" ShowArrow="false" Width="min(24rem, calc(100vw - 6rem))">
                    <Trigger>
                        <OmniBadge Content="@_cabecalho.NaoLidas" Visible="@(_cabecalho.NaoLidas > 0)"
                                   Variant="BadgeVariant.Accent" Overlap="true" Bordered="true">
                            <OmniButton @ref="_botaoSino" Icon="bell" IconOnly="true" Variant="ButtonVariant.Ghost"
                                        aria-label="@RotuloSino" aria-haspopup="dialog" aria-expanded="@_sinoAberto.ToString().ToLowerInvariant()" />
                        </OmniBadge>
                    </Trigger>
                    <ChildContent>
                        <div class="notification-panel">
                            <OmniNotificationCenter ItemsProvider="_cabecalho.ConsultarAsync" MarkRead="LerPeloSinoAsync"
                                                    ExecuteAction="_cabecalho.ExecutarAsync" PageSize="2" />
                        </div>
                    </ChildContent>
                </OmniPopover>
            </div>
        </OmniAppBar>
        <OmniButton Icon="plus" Disabled="@_sinoAberto" OnClick="@(_ => _cabecalho.ReceberPedido())">
            Simular chegada de notificação
        </OmniButton>

        @code {
            private readonly CaixaNotificacoesDemo _cabecalho = new();
            private bool _sinoAberto;
            private OmniButton? _botaoSino;

            private async Task RestaurarFocoSinoAsync()
            {
                if (!_sinoAberto && _botaoSino is not null)
                    await _botaoSino.Element.FocusAsync(preventScroll: true);
            }

            private string RotuloSino => _cabecalho.NaoLidas switch
            {
                0 => "Notificações, todas lidas",
                1 => "Notificações, uma não lida",
                var total => $"Notificações, {total} não lidas"
            };

            private async ValueTask LerPeloSinoAsync(IReadOnlyList<string> ids, CancellationToken token)
            {
                await _cabecalho.LerAsync(ids, token);
                await InvokeAsync(StateHasChanged);
            }
        }
        """;

    private Task AlternarVaziaAsync()
    {
        _cronologica.Vazia = !_cronologica.Vazia;
        return _central!.ReloadAsync();
    }

    private Task SimularErroAsync()
    {
        _cronologica.FalharConsulta = true;
        return _central!.ReloadAsync();
    }

    private const string CodigoLista = """
        <OmniNotificationCenter ItemsProvider="ConsultarAsync" MarkRead="LerAsync"
                                ExecuteAction="ExecutarAsync" PageSize="3" />

        // eventos contém NotificationItem; a origem define a ordem antes da paginação.
        ValueTask<OmniItemsPage<NotificationItem>> ConsultarAsync(OmniItemsRequest q, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var pagina = eventos.OrderByDescending(n => n.CreatedAt).ThenBy(n => n.Id)
                                .Skip(q.Skip).Take(q.Take).ToArray();
            return ValueTask.FromResult(new OmniItemsPage<NotificationItem>(pagina, eventos.Count));
        }
        """;

    private const string CodigoGrupos = """
        <OmniNotificationCenter Grouped="true" GroupsProvider="GruposAsync"
                                GroupItemsProvider="ConsultarGrupoAsync" MarkGroupRead="LerGrupoAsync"
                                MarkRead="LerAsync" ExecuteAction="ExecutarAsync" PageSize="2" />

        // origem contém pares (Grupo, Item). Calcule os totais antes de paginar.
        ValueTask<IReadOnlyList<NotificationGroup>> GruposAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            return ValueTask.FromResult<IReadOnlyList<NotificationGroup>>(origem.GroupBy(x => x.Grupo)
                .Select(g => new NotificationGroup(g.Key, g.Key, g.Count(x => !x.Item.IsRead))).ToArray());
        }

        ValueTask<OmniItemsPage<NotificationItem>> ConsultarGrupoAsync(string id, OmniItemsRequest q, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var itens = origem.Where(x => x.Grupo == id).Select(x => x.Item)
                              .OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).ToArray();
            return ValueTask.FromResult(new OmniItemsPage<NotificationItem>(
                itens.Skip(q.Skip).Take(q.Take).ToArray(), itens.Length));
        }
        """;
}
