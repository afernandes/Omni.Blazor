using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Display;

public sealed class OmniNotificationCenterTests : TestContextBase
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MarkRead_GrupoAlteradoDuranteComando_IgnoraRespostaDoGrupoAnterior(bool falha)
    {
        var resposta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var consultas = 0;
        var erros = 0;
        var view = Render<OmniNotificationCenter>(p => p.Add(x => x.Grouped, true)
            .Add(x => x.GroupsProvider, _ => ValueTask.FromResult<IReadOnlyList<NotificationGroup>>(
                [new("a", "Primeiro", 1), new("b", "Segundo", 1)]))
            .Add(x => x.GroupItemsProvider, (id, _, _) =>
            {
                consultas++;
                return ValueTask.FromResult(new OmniItemsPage<NotificationItem>(
                    [new("1", id, null, DateTimeOffset.UnixEpoch)], 1));
            })
            .Add(x => x.MarkRead, (_, _) => new ValueTask(resposta.Task))
            .Add(x => x.OperationFailed, _ => { erros++; }));

        var comando = view.Find("li button").ClickAsync(new());
        view.WaitForAssertion(() => Assert.True(view.Find("li button").HasAttribute("disabled")));
        await view.FindAll(".group-heading")[1].ClickAsync(new());
        if (falha) resposta.SetException(new InvalidOperationException());
        else resposta.SetResult();
        await comando;

        Assert.Equal("b", view.Find("li .notification-title").TextContent.Trim());
        Assert.Equal(2, consultas);
        Assert.Equal(0, erros);
        Assert.Empty(view.FindAll("li [role=alert], li [role=status]"));
        Assert.False(view.Find("li button").HasAttribute("disabled"));
    }

    [Fact]
    public async Task ReloadAsync_UltimaPaginaRemovida_VoltaParaPaginaValida()
    {
        var total = 2;
        var view = Render<OmniNotificationCenter>(p => p.Add(x => x.PageSize, 1)
            .Add(x => x.ItemsProvider, (query, _) =>
            {
                NotificationItem[] itens = query.Skip < total
                    ? [new(query.Skip.ToString(), $"Evento {query.Skip}", null, DateTimeOffset.UnixEpoch)]
                    : [];
                return ValueTask.FromResult(new OmniItemsPage<NotificationItem>(itens, total));
            }));
        await view.Find("footer button:last-child").ClickAsync(new());
        Assert.Contains("Evento 1", view.Find("li").TextContent);
        total = 1;
        await view.InvokeAsync(() => view.Instance.ReloadAsync());
        Assert.Contains("Evento 0", view.Find("li").TextContent);
        Assert.Empty(view.FindAll("footer"));
    }

    [Fact]
    public async Task MarkGroupRead_GrupoComDuasPaginas_AtualizaContagemEMantemSeveridade()
    {
        var lidas = false;
        var view = Render<OmniNotificationCenter>(p => p
            .Add(x => x.Grouped, true)
            .Add(x => x.PageSize, 1)
            .Add(x => x.GroupsProvider, _ => ValueTask.FromResult<IReadOnlyList<NotificationGroup>>([new("g", "Operação", lidas ? 0 : 2)]))
            .Add(x => x.GroupItemsProvider, (_, query, _) => ValueTask.FromResult(new OmniItemsPage<NotificationItem>(
                [new NotificationItem(query.Skip.ToString(), $"Evento {query.Skip}", null, DateTimeOffset.UnixEpoch, lidas) { Severity = NotificationSeverity.Error }], 2)))
            .Add(x => x.MarkGroupRead, (id, _) =>
            {
                Assert.Equal("g", id);
                lidas = true;
                return ValueTask.CompletedTask;
            }));
        Assert.Equal("2", view.Find(".group-count").TextContent);
        await view.Find("footer button:last-child").ClickAsync(new());
        Assert.Contains("Evento 1", view.Markup);
        await view.Find(".group-action button").ClickAsync(new());
        Assert.Empty(view.FindAll(".group-count"));
        Assert.NotNull(view.Find(".omni-notification-read[data-severity=Error]"));
        await view.Find("footer button").ClickAsync(new());
        Assert.Contains("Evento 0", view.Find(".omni-notification-read").TextContent);
    }

    [Fact]
    public async Task ExecuteAction_FalhaRecuperavel_RepeteComandoUmaVezPorAcionamento()
    {
        var concluir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var chamadas = 0;
        var item = new NotificationItem("n", "Evento", null, DateTimeOffset.UnixEpoch)
        {
            Actions = [new("insegura", "Não renderizar", "javascript:alert(1)"), new("sync", "Sincronizar", CanRetry: true)]
        };
        var view = Render<OmniNotificationCenter>(p => p
            .Add(x => x.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<NotificationItem>([item], 1)))
            .Add(x => x.ExecuteAction, async (id, action, token) =>
            {
                Assert.Equal(("n", "sync"), (id, action));
                if (++chamadas == 1) throw new InvalidOperationException();
                await concluir.Task.WaitAsync(token);
            }));
        Assert.Empty(view.FindAll("li a"));
        await view.Find("li button").ClickAsync(new());
        Assert.NotNull(view.Find("li [role=alert]"));
        var pendente = view.Find("li button").ClickAsync(new());
        view.WaitForAssertion(() => Assert.True(view.Find("li button").HasAttribute("disabled")));
        await view.Find("li button").ClickAsync(new());
        concluir.SetResult();
        await pendente;
        Assert.Equal(2, chamadas);
        Assert.NotNull(view.Find("li [role=status]"));
    }

    [Fact]
    public async Task SelecionarGrupo_ConsultaAnteriorAtrasada_PreservaCategoriaAtual()
    {
        var resposta = new TaskCompletionSource<OmniItemsPage<NotificationItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken anterior = default;
        var view = Render<OmniNotificationCenter>(p => p.Add(x => x.Grouped, true)
            .Add(x => x.GroupsProvider, _ => ValueTask.FromResult<IReadOnlyList<NotificationGroup>>(
                [new("a", "Primeiro", 0), new("b", "Segundo", 0), new("c", "Terceiro", 0)]))
            .Add(x => x.GroupItemsProvider, (id, _, token) =>
            {
                if (id == "b")
                {
                    anterior = token;
                    return new ValueTask<OmniItemsPage<NotificationItem>>(resposta.Task);
                }
                return ValueTask.FromResult(new OmniItemsPage<NotificationItem>(
                    [new(id, id, null, DateTimeOffset.UnixEpoch)], 1));
            }));
        var pendente = view.FindAll(".group-heading")[1].ClickAsync(new());
        view.WaitForAssertion(() => Assert.True(anterior.CanBeCanceled));
        await view.FindAll(".group-heading")[2].ClickAsync(new());
        Assert.True(anterior.IsCancellationRequested);
        resposta.SetResult(new([], 0));
        await pendente;
        Assert.Contains("c", view.Find("li .notification-title").TextContent);
    }

    [Fact]
    public async Task Dispose_ConsultaPendente_CancelaProvider()
    {
        var pendente = new TaskCompletionSource<OmniItemsPage<NotificationItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var capturado = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var iniciar = false;
        var view = Render<OmniNotificationCenter>(p => p.Add(x => x.ItemsProvider, (_, token) =>
        {
            if (!iniciar) return ValueTask.FromResult(new OmniItemsPage<NotificationItem>([], 0));
            capturado.SetResult(token);
            return new(pendente.Task);
        }));
        iniciar = true;
        var consulta = view.InvokeAsync(() => view.Instance.ReloadAsync());
        var token = await capturado.Task;
        await view.InvokeAsync(() => view.Instance.Dispose());
        Assert.True(token.IsCancellationRequested);
        pendente.SetResult(new([], 0));
        await consulta;
    }

    [Fact]
    public void Render_NotificacaoComUrlPerigosa_ExibeTextoSemLink()
    {
        var view = Render<OmniNotificationCenter>(p => p.Add(x => x.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<NotificationItem>([new("n1", "Pedido", "Preparar", DateTimeOffset.UnixEpoch, Href: "javascript:alert(1)")], 1)))
            .Add(x => x.Class, "custom").Add(x => x.Style, "margin:1px").AddUnmatched("data-test", "notifications"));
        view.WaitForAssertion(() => Assert.Single(view.FindAll("li")));
        Assert.Empty(view.FindAll("li a"));
        Assert.EndsWith("custom", view.Find("section").ClassName);
        Assert.Equal("margin:1px", view.Find("section").GetAttribute("style"));
    }

    [Fact]
    public async Task MarkRead_FalhaNoBackend_MantemNaoLidaEPermiteNovaTentativa()
    {
        var view = Render<OmniNotificationCenter>(p => p.Add(x => x.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<NotificationItem>([new("n1", "Pedido", null, DateTimeOffset.UnixEpoch)], 1)))
            .Add(x => x.MarkRead, (_, _) => ValueTask.FromException(new InvalidOperationException("secret"))));
        await view.Find("li button").ClickAsync(new());
        Assert.NotNull(view.Find("[role=alert]"));
        Assert.NotNull(view.Find(".omni-notification-unread"));
        Assert.DoesNotContain("secret", view.Markup);
    }
}
