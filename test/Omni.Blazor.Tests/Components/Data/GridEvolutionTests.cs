using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class GridEvolutionTests : TestContextBase
{
    private static RenderFragment Column(ColumnFilterType type, params FilterOperator[] operators) => b =>
    {
        b.OpenComponent<OmniDataGridColumn<int>>(0);
        b.AddAttribute(1, "Title", "N");
        b.AddAttribute(2, "PropertyName", "N");
        b.AddAttribute(3, "Property", (Func<int, object>)(x => x));
        b.AddAttribute(4, "Filterable", true);
        b.AddAttribute(5, "Groupable", true);
        b.AddAttribute(6, "FilterType", type);
        b.AddAttribute(7, "FilterOperators", operators);
        b.AddAttribute(8, "FilterSelectOptions", new object[] { 1, 10 });
        b.AddAttribute(9, "Aggregate", AggregateFunction.Sum);
        b.CloseComponent();
    };

    [Fact]
    public async Task Filter_NumberEquals_MatchesOnlyExactValue()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 10, 21, 2 })
            .Add(g => g.AllowColumnFilter, true).Add(g => g.Columns, Column(ColumnFilterType.Number, FilterOperator.Equals)));
        var editor = grid.FindComponent<OmniNumeric<decimal?>>();
        await grid.InvokeAsync(() => editor.Instance.ValueChanged.InvokeAsync(1m));
        Assert.Equal("1", Assert.Single(grid.FindAll("tbody tr")).TextContent.Trim());
        var state = grid.Instance.CaptureViewState();
        Assert.Equal(FilterOperator.Equals, Assert.Single(state.Filters).Operator);
        await grid.InvokeAsync(() => editor.Instance.ValueChanged.InvokeAsync(null));
        Assert.Equal(4, grid.FindAll("tbody tr").Count);
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(state));
        Assert.Equal(1m, editor.Instance.Value);
    }

    [Theory]
    [InlineData(ColumnFilterType.Number, "1.5", typeof(decimal))]
    [InlineData(ColumnFilterType.Date, "2026-12-20", typeof(DateTime))]
    [InlineData(ColumnFilterType.Boolean, "False", typeof(bool))]
    [InlineData(ColumnFilterType.Select, "10", typeof(int))]
    [InlineData(ColumnFilterType.Text, "foo", typeof(string))]
    public async Task ApplyViewStateAsync_TypedFilter_RestoresProviderValue(ColumnFilterType type, string input, Type expected)
    {
        GridState<int>? query = null;
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.DataProvider, (s, _) =>
        {
            query = s;
            return ValueTask.FromResult(new GridLoadResult<int>([], 0));
        }).Add(g => g.AllowColumnFilter, true).Add(g => g.Columns, Column(type, FilterOperator.Equals)));
        var state = grid.Instance.CaptureViewState();
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(state with
        {
            Filters = [new("N", FilterOperator.Equals, input)]
        }));
        Assert.IsType(expected, Assert.Single(query!.Filters).Value);
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(state with
        {
            Filters = [new("N", FilterOperator.Contains, input)]
        }));
        Assert.Empty(query.Filters);
    }

    [Fact]
    public async Task Render_PresentationOnly_PreservesQueryUntilInvalidated()
    {
        var calls = 0;
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.DataProvider, (_, _) =>
            ValueTask.FromResult(new GridLoadResult<int>([++calls], 1))).Add(g => g.Columns, Column(ColumnFilterType.Text)));
        for (var i = 0; i < 5; i++) grid.Render(p => p.Add(g => g.Style, $"width:{100 + i}px"));
        Assert.Equal(1, calls);
        grid.Render(p => p.Add(g => g.QueryVersion, 1L));
        Assert.Equal(2, calls);
        await grid.InvokeAsync(grid.Instance.RefreshAsync);
        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task GroupByAsync_ServerPage_UsesProviderKeyCountAndAggregate()
    {
        GridState<int>? query = null;
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.DataProvider, (s, _) =>
        {
            query = s;
            return ValueTask.FromResult(new GridLoadResult<int>([1, 2], 100,
                [new GroupResult<int>("N", "SERVIDOR", [1, 2], Aggregates: new Dictionary<string, object?> { ["N"] = 505 }) { TotalCount = 100 }]));
        }).Add(g => g.AllowGrouping, true).Add(g => g.ShowGroupFooters, true)
            .Add(g => g.PageSize, 2).Add(g => g.Columns, Column(ColumnFilterType.Number)));
        await grid.InvokeAsync(() => grid.Instance.GroupByAsync("N"));
        Assert.Equal("N", Assert.Single(query!.GroupBy));
        Assert.Equal("SERVIDOR", Assert.Single(grid.FindAll(".omni-grid-group-key")).TextContent.Trim());
        Assert.Contains("100", grid.Find(".omni-grid-group-count").TextContent);
        Assert.Contains("505", grid.Find(".omni-grid-group-footer .omni-grid-aggregate-value").TextContent);
    }

    [Fact]
    public async Task GridRowsChanged_LargeSelection_IndexesOncePerRender()
    {
        int calls = 0;
        var selected = Enumerable.Range(20000, 10000).ToHashSet();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.DataProvider, (q, _) =>
            ValueTask.FromResult(new GridLoadResult<int>(Enumerable.Range(q.Skip, q.Top).ToArray(), 1000000)))
            .Add(g => g.Virtualize, true).Add(g => g.RemoteVirtualize, true)
            .Add(g => g.KeySelector, i => { calls++; return i; }).Add(g => g.AllowMultiSelection, true)
            .Add(g => g.SelectedItems, selected).Add(g => g.Columns, Column(ColumnFilterType.Number)));
        calls = 0;
        await grid.Instance.GridRowsChanged(1, 1, 1000, 10, 44);
        Assert.InRange(calls, 10000, 10200);
        var first = int.Parse(grid.Find("tr[data-remote-index]").GetAttribute("data-remote-index")!);
        selected.Remove(20000);
        selected.Add(first);
        grid.Render();
        Assert.True(grid.FindComponents<OmniCheckBox>()[1].Instance.Value);
    }

    [Fact]
    public async Task ChangeSizeAsync_OptionalPersistence_ClampsPageAndRestoresSize()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, Enumerable.Range(1, 6))
            .Add(g => g.PageSizeOptions, new[] { 2, 4 }).Add(g => g.AllowPaging, true)
            .Add(g => g.PersistPaging, true).Add(g => g.Columns, Column(ColumnFilterType.Number)));
        await grid.InvokeAsync(() => grid.FindComponent<OmniSelect<int>>().Instance.ValueChanged.InvokeAsync(2));
        Assert.Equal(2, grid.FindAll("tbody tr").Count);
        var state = grid.Instance.CaptureViewState();
        Assert.Equal(2, state.PageSize);
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(state with { PageIndex = 999 }));
        Assert.Equal(2, grid.Instance.CaptureViewState().PageIndex);
        Assert.Equal("5", grid.Find("tbody tr").TextContent.Trim());
    }

    [Fact]
    public void MoveColumn_MenuButton_ChangesPersistedOrder()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1 })
            .Add(g => g.AllowColumnReorder, true).Add(g => g.Columns, GridColumnWindowTests.Columns(count: 3)));
        grid.Find(".omni-grid-colmenu-wrap button").Click();
        grid.FindAll(".omni-grid-colmenu-item button")[1].Click();
        Assert.Equal("C1", grid.Instance.CaptureViewState().Columns[0].Property);
    }
}
