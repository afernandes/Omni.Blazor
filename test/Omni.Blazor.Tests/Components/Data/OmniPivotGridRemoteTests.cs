using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class OmniPivotGridRemoteTests : TestContextBase
{
    [Fact]
    public async Task AggregateProvider_DrillDownEnviada_UsaIdentidadeEstavel()
    {
        var requests = new List<PivotAggregateRequest>();
        var view = Render<OmniPivotGrid<int>>(p => p.Add(x => x.AggregateProvider, (request, _) =>
        {
            requests.Add(request);
            return ValueTask.FromResult(new PivotAggregatePage([new("total", "Total")], [new("loja-1", request.ParentId is null ? "Loja" : "Produtos", [12.34m], request.ParentId is null)], 1));
        }));
        view.WaitForAssertion(() => Assert.Contains("12", view.Find("tbody").TextContent));
        await view.Find("tbody button").ClickAsync(new());
        Assert.Equal("loja-1", requests[^1].ParentId);
        Assert.Contains("Produtos", view.Find("tbody").TextContent);
        await view.Find(".omni-pivot > button").ClickAsync(new());
        Assert.Null(requests[^1].ParentId);
    }

    [Fact]
    public void AggregateProvider_MatrizMaiorQueLimite_ExibeFalhaSemRenderizarDados()
    {
        Exception? failure = null;
        var view = Render<OmniPivotGrid<int>>(p => p.Add(x => x.MaxCells, 1)
            .Add(x => x.AggregationFailed, (Exception error) => failure = error)
            .Add(x => x.AggregateProvider, (_, _) => ValueTask.FromResult(new PivotAggregatePage([new("a", "A"), new("b", "B")], [new("row", "Row", [1m, 2m])], 1))));
        view.WaitForAssertion(() => Assert.NotNull(failure));
        Assert.Single(view.FindAll("[role=alert]"));
        Assert.Empty(view.FindAll("table"));
    }

    [Fact]
    public async Task RefreshAggregatesAsync_RespostaAntigaDepoisDaNova_PreservaMatrizMaisRecente()
    {
        var old = new TaskCompletionSource<PivotAggregatePage>(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        var view = Render<OmniPivotGrid<int>>(p => p.Add(x => x.AggregateProvider, (_, _) => ++calls == 1 ? new(old.Task) : ValueTask.FromResult(new PivotAggregatePage([new("a", "A")], [new("new", "Novo", [2m])], 1))));
        await view.InvokeAsync(() => view.Instance.RefreshAggregatesAsync());
        old.SetResult(new([new("a", "A")], [new("old", "Antigo", [1m])], 1));
        view.WaitForAssertion(() => Assert.Contains("Novo", view.Find("tbody").TextContent));
        Assert.DoesNotContain("Antigo", view.Markup);
    }

    [Fact]
    public async Task BackAggregateAsync_DrillOnSecondPage_RestoresOffsetAndParent()
    {
        var requests = new List<PivotAggregateRequest>();
        var view = Render<OmniPivotGrid<int>>(p => p.Add(x => x.AggregatePageSize, 1)
            .Add(x => x.AggregateProvider, (request, _) =>
            {
                requests.Add(request);
                return ValueTask.FromResult(new PivotAggregatePage([new("a", "A")],
                    [new("row", "Row", [2m], request.ParentId is null)], 2));
            }));
        await view.FindAll("button").Last().ClickAsync(new());
        Assert.Equal(1, requests[^1].Skip);
        await view.Find("tbody button").ClickAsync(new());
        Assert.Equal("row", requests[^1].ParentId);
        await view.Find(".omni-pivot > button").ClickAsync(new());
        Assert.Null(requests[^1].ParentId);
        Assert.Equal(1, requests[^1].Skip);
    }
}
