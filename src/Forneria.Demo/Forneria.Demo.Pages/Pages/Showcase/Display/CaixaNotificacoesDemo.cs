using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Display;

internal sealed class CaixaNotificacoesDemo
{
    private readonly List<(string Grupo, NotificationItem Item)> _eventos;
    private bool _primeiraTentativa = true;
    private int _ultimoPedido = 1844;
    internal bool Vazia { get; set; }
    internal int NaoLidas => _eventos.Count(x => !x.Item.IsRead);
    internal bool FalharConsulta { get; set; }

    internal CaixaNotificacoesDemo()
    {
        var agora = DateTimeOffset.UtcNow;
        _eventos =
        [
            ("Integrações", new("sync", "Falha ao sincronizar o pedido #1842", "O serviço de estoque expirou antes de confirmar o envio.", agora)
            {
                Severity = NotificationSeverity.Error,
                Actions = [new("reprocessar", "Reprocessar", CanRetry: true)]
            }),
            ("Aprovações", new("pedido", "Pedido #1843 aguarda aprovação", "A operação solicitou revisão do desconto antes do faturamento.", agora.AddMinutes(-8))
            {
                Icon = "file", Actions = [new("revisar", "Revisar pedido")]
            }),
            ("Menções", new("mencao", "Ana mencionou você no pedido #1844", "Confira a observação sobre o endereço de entrega.", agora.AddMinutes(-17)) { Icon = "mail" }),
            ("Integrações", new("catalogo", "Catálogo recebido", "42 produtos atualizados.", agora.AddHours(-1)) { Severity = NotificationSeverity.Success }),
            ("Integrações", new("estoque", "Estoque em processamento", "A atualização segue na fila de importação.", agora.AddHours(-2)) { Severity = NotificationSeverity.Info })
        ];
    }

    internal void ReceberPedido()
    {
        int numero = ++_ultimoPedido;
        var item = new NotificationItem($"pedido-{numero}", $"Pedido #{numero} recebido",
            "Um novo pedido aguarda conferência.", DateTimeOffset.UtcNow)
        {
            Icon = "file",
            Severity = NotificationSeverity.Info
        };
        _eventos.Add(("Aprovações", item));
    }

    internal ValueTask<OmniItemsPage<NotificationItem>> ConsultarAsync(OmniItemsRequest request, CancellationToken token) =>
        PaginarAsync(null, request, token);

    internal ValueTask<OmniItemsPage<NotificationItem>> ConsultarGrupoAsync(string id, OmniItemsRequest request, CancellationToken token) =>
        PaginarAsync(id, request, token);

    private ValueTask<OmniItemsPage<NotificationItem>> PaginarAsync(string? grupo, OmniItemsRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (FalharConsulta)
        {
            FalharConsulta = false;
            throw new InvalidOperationException("Consulta indisponível na simulação.");
        }
        var eventos = _eventos.Where(x => !Vazia && (grupo is null || x.Grupo == grupo))
            .Select(x => x.Item).OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).ToArray();
        return ValueTask.FromResult(new OmniItemsPage<NotificationItem>(eventos.Skip(request.Skip).Take(request.Take).ToArray(), eventos.Length));
    }

    internal ValueTask<IReadOnlyList<NotificationGroup>> GruposAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<NotificationGroup>>(_eventos.GroupBy(x => x.Grupo)
            .Select(g => new NotificationGroup(g.Key, g.Key, g.Count(x => !x.Item.IsRead))).ToArray());
    }

    internal ValueTask LerGrupoAsync(string grupo, CancellationToken token) =>
        LerAsync(_eventos.Where(x => x.Grupo == grupo).Select(x => x.Item.Id).ToArray(), token);

    internal ValueTask LerAsync(IReadOnlyList<string> ids, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        for (int i = 0; i < _eventos.Count; i++)
        {
            var (grupo, item) = _eventos[i];
            if (ids.Contains(item.Id)) _eventos[i] = (grupo, item with { IsRead = true });
        }
        return ValueTask.CompletedTask;
    }

    internal async ValueTask ExecutarAsync(string id, string acao, CancellationToken token)
    {
        await Task.Delay(250, token);
        int indice = _eventos.FindIndex(x => x.Item.Id == id);
        var (grupo, item) = _eventos[indice];
        if (acao == "reprocessar" && _primeiraTentativa)
        {
            _primeiraTentativa = false;
            throw new InvalidOperationException("Serviço indisponível na primeira tentativa.");
        }
        _eventos[indice] = (grupo, acao switch
        {
            "reprocessar" => item with { Title = "Pedido #1842 sincronizado", Body = "O estoque confirmou o recebimento.", Severity = NotificationSeverity.Success, Actions = [] },
            "revisar" => item with { Body = "Pedido #1843 · 4 itens · Desconto solicitado de 12%. Justificativa: compra em volume.", Actions = [] },
            _ => throw new InvalidOperationException("Ação desconhecida.")
        });
    }
}
