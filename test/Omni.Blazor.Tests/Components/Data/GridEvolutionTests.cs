using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Reporting;
using Omni.Blazor.Spreadsheet;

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
    public async Task SetSortAsync_FilteredGrid_PreservesCriteriaAndSkipsDuplicateRequest()
    {
        var requests = new List<GridState<int>>();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Column(ColumnFilterType.Number, FilterOperator.Between))
            .Add(g => g.AllowColumnFilter, true).Add(g => g.DebounceMs, 10000)
            .Add(g => g.DataProvider, (state, _) =>
            {
                requests.Add(state);
                return ValueTask.FromResult(new GridLoadResult<int>([3], 1));
            }));
        await grid.InvokeAsync(() => grid.Instance.SetColumnFilterAsync("N", FilterOperator.Between, "2", "4"));
        Assert.Equal(2m, Assert.Single(requests[^1].Filters).Value);
        await grid.InvokeAsync(() => grid.Instance.SetSortAsync("N", SortDirection.Descending));
        await grid.InvokeAsync(() => grid.Instance.SetSortAsync("N", SortDirection.Descending));
        Assert.Equal(3, requests.Count);
        Assert.Equal(SortDirection.Descending, Assert.Single(requests[^1].Sort).Direction);
        Assert.Equal(4m, Assert.Single(requests[^1].Filters).SecondValue);
        await grid.InvokeAsync(() => grid.Instance.SetSortAsync("N", SortDirection.None));
        Assert.Empty(requests[^1].Sort);
        await grid.InvokeAsync(() => grid.Instance.SetColumnFilterAsync("N", null));
        Assert.Empty(requests[^1].Filters);
    }

    [Fact]
    public async Task SetColumnFilterAsync_InvalidBound_LeavesPreviousResultsIntact()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2, 3 })
            .Add(g => g.AllowColumnFilter, true)
            .Add(g => g.Columns, Column(ColumnFilterType.Number, FilterOperator.GreaterThan)));
        await grid.InvokeAsync(() => grid.Instance.SetColumnFilterAsync("N", FilterOperator.GreaterThan, "2"));
        await Assert.ThrowsAsync<ArgumentException>(() => grid.InvokeAsync(() =>
            grid.Instance.SetColumnFilterAsync("N", FilterOperator.GreaterThan, "invalid")));
        Assert.Equal("3", Assert.Single(grid.FindAll("tbody tr")).TextContent.Trim());
        Assert.Equal(2m, Assert.Single(grid.Instance.CaptureQuery(0, 10).Filters).Value);
    }

    [Fact]
    public async Task GroupByAsync_PagedLocalTotals_FollowsCurrentGroupWindow()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 1, 2, 2, 3 })
            .Add(g => g.AllowGrouping, true).Add(g => g.ShowGroupFooters, true)
            .Add(g => g.AllowPaging, true).Add(g => g.PageSize, 1)
            .Add(g => g.Columns, Column(ColumnFilterType.Number)));
        await grid.InvokeAsync(() => grid.Instance.GroupByAsync("N"));
        Assert.Equal("1", grid.Find(".omni-grid-group-key").TextContent.Trim());
        await grid.FindAll(".omni-grid-pager button").Last().ClickAsync();
        Assert.Equal("2", grid.Find(".omni-grid-group-key").TextContent.Trim());
        Assert.StartsWith("4", grid.Find(".omni-grid-group-footer .omni-grid-aggregate-value").TextContent.Trim());
        await grid.InvokeAsync(grid.Instance.ClearGroupingAsync);
        Assert.Empty(grid.FindAll(".omni-grid-group-row"));
    }

    [Fact]
    public async Task Render_PassiveRows_BindsClickOnlyWhenRequested()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 7 })
            .Add(g => g.Columns, Column(ColumnFilterType.Number)));
        await Assert.ThrowsAsync<MissingEventHandlerException>(() => grid.Find("tbody tr").ClickAsync());
        int clicked = 0;
        grid.Render(p => p.Add(g => g.OnRowClick, value => clicked = value));
        await grid.Find("tbody tr").ClickAsync();
        Assert.Equal(7, clicked);
    }

    [Fact]
    public async Task RefreshAsync_SupersededSlowRead_CancelsAndIgnoresLateDisconnect()
    {
        var delayed = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken captured = default;
        int calls = 0;
        var failures = new List<Exception>();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Column(ColumnFilterType.Number))
            .Add(g => g.DataLoadFailed, failures.Add)
            .Add(g => g.DataProvider, (_, token) =>
            {
                if (++calls != 2) return ValueTask.FromResult(new GridLoadResult<int>([calls], 1));
                captured = token;
                return new ValueTask<GridLoadResult<int>>(delayed.Task);
            }));
        var slow = grid.InvokeAsync(grid.Instance.RefreshAsync);
        grid.WaitForAssertion(() => Assert.NotEmpty(grid.FindAll("[aria-busy=true]")));
        await grid.InvokeAsync(grid.Instance.RefreshAsync);
        Assert.True(captured.IsCancellationRequested);
        delayed.SetException(new IOException("Disconnected"));
        await slow;
        Assert.Empty(failures);
        Assert.Empty(grid.FindAll("[aria-busy=true]"));
        Assert.Equal("3", grid.Find("tbody tr").TextContent.Trim());
    }

    [Fact]
    public async Task RefreshAsync_ImmediateProvider_RendersOnlyFinalRows()
    {
        int value = 1;
        var rendered = new List<int>();
        RenderFragment columns = builder =>
        {
            builder.OpenComponent<OmniDataGridColumn<int>>(0);
            builder.AddAttribute(1, "Title", "N");
            builder.AddAttribute(2, "Property", (Func<int, object>)(item =>
            {
                rendered.Add(item);
                return item;
            }));
            builder.CloseComponent();
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, columns)
            .Add(g => g.DataProvider, (_, _) => ValueTask.FromResult(new GridLoadResult<int>([value], 1))));
        rendered.Clear();
        value = 2;
        await grid.InvokeAsync(grid.Instance.RefreshAsync);
        Assert.Equal([2], rendered);
        Assert.Equal("2", grid.Find("tbody tr").TextContent.Trim());
    }

    [Fact]
    public async Task RefreshAsync_ListShrinks_ClampsAndClearsPage()
    {
        List<int> rows = [1, 2, 3];
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, rows)
            .Add(g => g.AllowPaging, true).Add(g => g.PageSize, 2)
            .Add(g => g.Columns, Column(ColumnFilterType.Number)));
        Assert.Equal(2, grid.FindAll("tbody tr").Count);
        rows.RemoveRange(0, 2);
        await grid.InvokeAsync(grid.Instance.RefreshAsync);
        Assert.Equal("3", grid.Find("tbody tr").TextContent.Trim());
        rows.Clear();
        await grid.InvokeAsync(grid.Instance.RefreshAsync);
        Assert.DoesNotContain("3", grid.Find("tbody").TextContent);
    }

    [Fact]
    public async Task RefreshAsync_EmptyCriteria_PreservesPageAndIndependentSnapshots()
    {
        var queries = new List<GridState<int>>();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.PageSize, 25)
            .Add(g => g.AllowPaging, true).Add(g => g.DataProvider, (query, _) =>
            {
                queries.Add(query);
                return ValueTask.FromResult(new GridLoadResult<int>([1], 1));
            }));
        await grid.InvokeAsync(grid.Instance.RefreshAsync);
        Assert.NotSame(queries[0], queries[^1]);
        Assert.All(queries, query =>
        {
            Assert.Equal((0, 25), (query.Skip, query.Top));
            Assert.Empty(query.Sort);
            Assert.Empty(query.ExpandedGroupPaths);
        });
    }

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

    [Fact]
    public async Task ExportXlsxAsync_AdvancedFilter_PreservesLiteralAndNumericCells()
    {
        var schema = DataFilterSchema<string>.Create(b => b.Field(x => x.Length));
        var query = schema.Query(q => q.Condition(x => x.Length, FilterOperator.GreaterThan, 2));
        RenderFragment columns = b =>
        {
            b.OpenComponent<OmniDataGridColumn<string>>(0);
            b.AddAttribute(1, "Title", "Code");
            b.AddAttribute(2, "Property", (Func<string, object>)(x => x));
            b.CloseComponent();
            b.OpenComponent<OmniDataGridColumn<string>>(3);
            b.AddAttribute(4, "Title", "Length");
            b.AddAttribute(5, "Property", (Func<string, object>)(x => x.Length));
            b.CloseComponent();
        };
        var grid = Render<OmniDataGrid<string>>(p => p.Add(g => g.Data, new[] { "x", "=1+2", "001" })
            .Add(g => g.Columns, columns).Add(g => g.FilterSchema, schema).Add(g => g.AdvancedFilter, query));
        Assert.Equal(2, grid.FindAll("tbody tr").Count);
        using var stream = new MemoryStream();
        await grid.InvokeAsync(() => grid.Instance.ExportXlsxAsync(stream));
        stream.Position = 0;
        using var archive = new System.IO.Compression.ZipArchive(stream);
        using var reader = new StreamReader(archive.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        var xml = await reader.ReadToEndAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.Contains("=1+2", xml);
        Assert.Contains(">001<", xml);
        Assert.Contains("<v>4</v>", xml);
        Assert.DoesNotContain("<f>", xml);
        Assert.DoesNotContain(">x<", xml);
    }

    [Fact]
    public async Task FilterOptionsProvider_DistinctKeys_RestoresNumericIdentityAndLimitsResize()
    {
        var calls = 0;
        OmniItemsProvider<object> provider = (request, token) =>
        {
            token.ThrowIfCancellationRequested();
            calls++;
            return ValueTask.FromResult(new OmniItemsPage<object>([1, 10], 2));
        };
        RenderFragment columns = b =>
        {
            b.OpenComponent<OmniDataGridColumn<int>>(0);
            b.AddAttribute(1, "Title", "N");
            b.AddAttribute(2, "Property", (Func<int, object>)(x => x));
            b.AddAttribute(3, "Filterable", true);
            b.AddAttribute(4, "FilterType", ColumnFilterType.Select);
            b.AddAttribute(5, "FilterOptionsProvider", provider);
            b.AddAttribute(6, "ParseFilterKey", (Func<string, object>)(key => int.Parse(key)));
            b.AddAttribute(7, "MaxResizeWidth", 140);
            b.CloseComponent();
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 10 })
            .Add(g => g.AllowColumnFilter, true).Add(g => g.Columns, columns));
        await grid.Find(".omni-select-trigger").ClickAsync(new());
        grid.WaitForAssertion(() => Assert.Equal(1, calls));
        var state = grid.Instance.CaptureViewState();
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(state with
        {
            Filters = [new("N", FilterOperator.Equals, "10")]
        }));
        Assert.Equal(10, grid.FindComponent<OmniSelect<object>>().Instance.Value);
        await grid.InvokeAsync(() => grid.Instance.OnColumnResized(0, 500));
        Assert.Equal("140px", Assert.Single(grid.Instance.CaptureViewState().Columns).Width);
    }

    [Fact]
    public async Task Filter_BetweenIncompleteBounds_AppliesOnlyCompleteRangeAndClears()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 10, 21, 2 })
            .Add(g => g.AllowColumnFilter, true).Add(g => g.Columns, Column(ColumnFilterType.Number, FilterOperator.Between)));
        var editors = grid.FindComponents<OmniNumeric<decimal?>>();
        await grid.InvokeAsync(() => editors[0].Instance.ValueChanged.InvokeAsync(2m));
        Assert.Empty(grid.Instance.CaptureViewState().Filters);
        await grid.InvokeAsync(() => editors[1].Instance.ValueChanged.InvokeAsync(10m));
        Assert.Equal(2, grid.FindAll("tbody tr").Count);
        await grid.InvokeAsync(() => editors[0].Instance.ValueChanged.InvokeAsync(null));
        Assert.Empty(grid.Instance.CaptureViewState().Filters);
    }

    [Fact]
    public void ColumnMenu_ContextClick_SortsAndPinsWithoutCyclingSort()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.AllowColumnMenu, true).Add(g => g.Columns, Column(ColumnFilterType.Number)));
        grid.Find("th[scope=col]").ContextMenu();
        grid.FindAll("[role=menuitem]")[1].Click();
        Assert.Equal("2", grid.Find("tbody tr").TextContent.Trim());
        Assert.Empty(grid.FindAll("[role=menuitem]"));
        grid.Find(".omni-popover-trigger").Click();
        grid.FindAll("[role=menuitem]")[2].Click();
        var state = grid.Instance.CaptureViewState();
        Assert.Equal(FrozenPosition.Left, Assert.Single(state.Columns).Frozen);
        Assert.Equal(SortDirection.Descending, Assert.Single(state.Sort).Direction);
    }

    [Fact]
    public async Task DistinctFilter_MultipleKeys_RoundTripsTypedSelectionAndClears()
    {
        RenderFragment columns = b =>
        {
            b.OpenComponent<OmniDataGridColumn<int>>(0);
            b.AddAttribute(1, "PropertyName", "N");
            b.AddAttribute(2, "Property", (Func<int, object>)(x => x));
            b.AddAttribute(3, "Filterable", true);
            b.AddAttribute(4, "DistinctFilter", true);
            b.CloseComponent();
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 1, 2, 3 })
            .Add(g => g.AllowColumnFilter, true).Add(g => g.Columns, columns));
        var filter = grid.FindComponent<OmniMultiSelect<object>>();
        Assert.True(filter.Instance.Searchable);
        Assert.Equal(new object[] { 1, 2, 3 }, filter.Instance.Items);
        await grid.InvokeAsync(() => filter.Instance.ValueChanged.InvokeAsync(new object[] { 1, 3 }));
        Assert.Equal(3, grid.FindAll("tbody tr").Count);
        var state = grid.Instance.CaptureViewState();
        await grid.InvokeAsync(() => filter.Instance.ValueChanged.InvokeAsync(null));
        Assert.Equal(4, grid.FindAll("tbody tr").Count);
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(state));
        Assert.Equal(new object[] { 1, 3 }, filter.Instance.Value);
        Assert.Equal(3, grid.FindAll("tbody tr").Count);
    }

    [Fact]
    public void ApplyGridFilters_DistinctKeys_CombinesAlternativesAndRejectsEmptyList()
    {
        var schema = DataFilterSchema<string>.Create(b => b.Field(x => x.Length));
        var source = new[] { "a", "bb", "ccc" }.AsQueryable();
        var filter = new FilterDescriptor("Length", FilterOperator.Equals, null) { Values = [1, 3] };
        var state = GridState<string>.Empty with { Filters = [filter] };
        Assert.Equal(new[] { "a", "ccc" }, source.ApplyGridFilters(state, schema).ToArray());
        Assert.Throws<InvalidOperationException>(() => source.ApplyGridFilters(
            state with { Filters = [filter with { Values = [] }] }, schema));
    }

    [Fact]
    public async Task LoadViewAsync_SwitchDuringRead_OnlyAppliesLatestNamedView()
    {
        JSInterop.Setup<bool>("omniBlazor.storageSet", _ => true).SetResult(true);
        JSInterop.Setup<bool>("omniBlazor.storageRemove", "omni.grid.views/grid/b").SetResult(true);
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.PersistKey, "grid").Add(g => g.ViewNames, new[] { "a", "b" })
            .Add(g => g.AllowSearch, true).Add(g => g.Columns, Column(ColumnFilterType.Number)));
        var initial = grid.Instance.CaptureViewState();
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(initial with { Search = "1" }));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SaveViewAsync("a")));
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(initial with { Search = "2" }));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SaveViewAsync("b")));
        string Json(string name) => (string)JSInterop.Invocations.Single(i => i.Identifier == "omniBlazor.storageSet"
            && Equals(i.Arguments[0], $"omni.grid.views/grid/{name}")).Arguments[1]!;
        var first = JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.grid.views/grid/a");
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.grid.views/grid/b").SetResult(Json("b"));
        var old = grid.InvokeAsync(() => grid.Instance.LoadViewAsync("a"));
        var current = grid.InvokeAsync(() => grid.Instance.LoadViewAsync("b"));
        first.SetResult(Json("a"));
        Assert.False(await old);
        Assert.True(await current);
        Assert.Equal("2", grid.Instance.CaptureViewState().Search);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.DeleteViewAsync("b")));
        await Assert.ThrowsAsync<ArgumentException>(() => grid.Instance.DeleteViewAsync("other"));
    }

    [Fact]
    public async Task SelectAllResultsAsync_ExcludeKey_DoesNotLoadPagesAndClearsOnQueryChange()
    {
        var calls = 0;
        GridResultSelection<int>? selection = null;
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.DataProvider, (_, _) =>
        {
            calls++;
            return ValueTask.FromResult(new GridLoadResult<int>([1, 2], 1000000));
        }).Add(g => g.AllowMultiSelection, true).Add(g => g.AllowSelectAllResults, true)
            .Add(g => g.KeySelector, row => row).Add(g => g.ResultSelectionChanged, value => selection = value)
            .Add(g => g.Columns, Column(ColumnFilterType.Number)));
        var before = calls;
        await grid.InvokeAsync(grid.Instance.SelectAllResultsAsync);
        Assert.Equal(0, selection!.Query.Top);
        var box = grid.FindComponents<OmniCheckBox>()[1];
        await grid.InvokeAsync(() => box.Instance.ValueChanged.InvokeAsync(false));
        Assert.Equal(1, Assert.Single(selection.ExcludedKeys));
        await grid.InvokeAsync(() => box.Instance.ValueChanged.InvokeAsync(true));
        Assert.Empty(selection.ExcludedKeys);
        Assert.Equal(before, calls);
        grid.Render(p => p.Add(g => g.QueryVersion, 2L));
        Assert.Null(selection);
    }

    [Fact]
    public async Task ExportFormattedXlsxAsync_InterleavedGroups_StylesAndSumsDecimals()
    {
        RenderFragment columns = b =>
        {
            b.OpenComponent<OmniDataGridColumn<int>>(0);
            b.AddAttribute(1, "Title", "Group");
            b.AddAttribute(2, "Property", (Func<int, object>)(x => x % 2));
            b.CloseComponent();
            b.OpenComponent<OmniDataGridColumn<int>>(3);
            b.AddAttribute(4, "Title", "Amount");
            b.AddAttribute(5, "Property", (Func<int, object>)(x => x / 10m));
            b.CloseComponent();
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2, 3 }).Add(g => g.Columns, columns));
        using var stream = new MemoryStream();
        var options = new GridXlsxOptions { GroupColumn = 0, SumColumns = [1] };
        await grid.InvokeAsync(() => grid.Instance.ExportFormattedXlsxAsync(stream, options));
        stream.Position = 0;
        using var archive = new System.IO.Compression.ZipArchive(stream);
        Assert.NotNull(archive.GetEntry("xl/styles.xml"));
        using var sheet = archive.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = System.Xml.Linq.XElement.Load(sheet);
        var ns = xml.Name.Namespace;
        Assert.Equal(3, xml.Descendants(ns + "row").Count(row => (string?)row.Attribute("outlineLevel") == "1"));
        var totals = xml.Descendants(ns + "c").Where(cell => (string?)cell.Attribute("s") == "4");
        Assert.Equal(new[] { "0.4", "0.2", "0.6" }, totals.Select(cell => cell.Value));
    }

    [Fact]
    public async Task SelectAllResultsAsync_Paging_PreservesExclusionsAndClearsOnSort()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.DataProvider, (state, _) =>
            ValueTask.FromResult(new GridLoadResult<int>([state.Skip + 1, state.Skip + 2], 4)))
            .Add(g => g.AllowPaging, true).Add(g => g.PageSize, 2)
            .Add(g => g.AllowMultiSelection, true).Add(g => g.AllowSelectAllResults, true)
            .Add(g => g.KeySelector, row => row).Add(g => g.Columns, Column(ColumnFilterType.Number)));
        await grid.InvokeAsync(grid.Instance.SelectAllResultsAsync);
        var first = grid.FindComponents<OmniCheckBox>()[1];
        await grid.InvokeAsync(() => first.Instance.ValueChanged.InvokeAsync(false));
        grid.FindAll(".omni-grid-pager button")[1].Click();
        Assert.True(grid.FindComponents<OmniCheckBox>()[1].Instance.Value);
        var header = grid.FindComponents<OmniCheckBox>()[0];
        await grid.InvokeAsync(() => header.Instance.ValueChanged.InvokeAsync(false));
        Assert.Equal(new object[] { 1, 3, 4 }, grid.Instance.ResultSelection!.ExcludedKeys.Order());
        grid.Find(".omni-grid-pager button").Click();
        Assert.False(grid.FindComponents<OmniCheckBox>()[1].Instance.Value);
        Assert.True(grid.FindComponents<OmniCheckBox>()[2].Instance.Value);
        grid.Find(".omni-grid-sort-button").Click();
        Assert.Null(grid.Instance.ResultSelection);
    }

    [Fact]
    public async Task FilterBuilder_OrQuery_UpdatesCountsAndPreservesBlankSelection()
    {
        var schema = DataFilterSchema<string>.Create(b => b.Field(x => x.Length));
        RenderFragment columns = b =>
        {
            b.OpenComponent<OmniDataGridColumn<string>>(0);
            b.AddAttribute(1, "PropertyName", "Kind");
            b.AddAttribute(2, "Property", (Func<string, object?>)(x => x == "a" ? null : x));
            b.AddAttribute(3, "Filterable", true);
            b.AddAttribute(4, "DistinctFilter", true);
            b.AddAttribute(5, "ShowFilterCounts", true);
            b.CloseComponent();
        };
        var grid = Render<OmniDataGrid<string>>(p => p.Add(g => g.Data, new[] { "a", "", "bb", "ccc" })
            .Add(g => g.AllowColumnFilter, true).Add(g => g.Columns, columns)
            .Add(g => g.FilterSchema, schema).Add(g => g.ShowFilterBuilder, true));
        var filter = grid.FindComponent<OmniMultiSelect<object>>();
        Assert.EndsWith("(2)", filter.Instance.TextSelector!(""));
        await grid.InvokeAsync(() => filter.Instance.ValueChanged.InvokeAsync(new object[] { "" }));
        var state = grid.Instance.CaptureViewState();
        Assert.Equal(2, grid.FindAll("tbody tr").Count);
        var query = schema.Query(q => q.Group(FilterLogic.Or, group => group
            .Condition(x => x.Length, FilterOperator.Equals, 1)
            .Condition(x => x.Length, FilterOperator.Equals, 2)));
        var editor = grid.FindComponent<OmniDataFilter<string>>();
        await grid.InvokeAsync(() => editor.Instance.ApplyQueryAsync(query));
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(state));
        Assert.Single(grid.FindAll("tbody tr"));
        Assert.EndsWith("(1)", filter.Instance.TextSelector!(""));
        Assert.Contains("bb", filter.Instance.Items!);
        Assert.DoesNotContain("ccc", filter.Instance.Items!);
    }

    [Fact]
    public async Task SavePersonalViewAsync_RenameAndRemoteRejection_PreservesIdentityAndSnapshot()
    {
        IReadOnlyList<GridPersonalView> views = [];
        var accepted = true;
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1 })
            .Add(g => g.Columns, Column(ColumnFilterType.Number)).Add(g => g.PersonalViews, views)
            .Add(g => g.PersonalViewsChanged, value => views = value)
            .Add(g => g.PersistPersonalViewsAsync, (_, _, _) => new(accepted)));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SavePersonalViewAsync("Plan", false)));
        var original = Assert.Single(views);
        grid.Render(p => p.Add(g => g.PersonalViews, views));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SavePersonalViewAsync(" plan ", false)));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SavePersonalViewAsync("Review", true, original.Id)));
        Assert.Equal(original with { Name = "Review", Favorite = true }, Assert.Single(views));
        grid.Render(p => p.Add(g => g.PersonalViews, views));
        accepted = false;
        Assert.False(await grid.InvokeAsync(() => grid.Instance.DeletePersonalViewAsync(original.Id)));
        Assert.Single(views);
    }

    [Fact]
    public void SettingsPanel_GroupColumn_UpdatesVisibleGroupState()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.AllowGrouping, true).Add(g => g.AllowSettingsPanel, true)
            .Add(g => g.Columns, Column(ColumnFilterType.Number)));
        grid.Find(".omni-grid-settings-button").Click();
        grid.Find(".omni-grid-setting button").Click();
        Assert.Equal("N", Assert.Single(grid.Instance.CaptureViewState().Groups).Property);
        grid.Find(".omni-grid-setting button").Click();
        Assert.Empty(grid.Instance.CaptureViewState().Groups);
    }

    [Fact]
    public async Task GroupByAsync_DeferredLevels_LoadsOnlyRequestedKeyPaths()
    {
        GridState<int>? last = null;
        RenderFragment columns = b =>
        {
            foreach (var property in new[] { "A", "B" })
            {
                b.OpenComponent<OmniDataGridColumn<int>>(0);
                b.SetKey(property);
                b.AddAttribute(1, "PropertyName", property);
                b.AddAttribute(2, "Groupable", true);
                b.AddAttribute(3, "Property", (Func<int, object>)(x => x));
                b.CloseComponent();
            }
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.DataProvider, (state, _) =>
        {
            last = state;
            var depth = state.ExpandedGroupPaths.Count;
            GroupResult<int> child = new("B", 7, depth == 2 ? [42] : []) { Deferred = depth < 2, TotalCount = 1 };
            GroupResult<int> parent = new("A", "X", [], depth == 0 ? null : [child]) { Deferred = depth == 0, TotalCount = depth == 0 ? 1 : null };
            return ValueTask.FromResult(new GridLoadResult<int>(depth == 2 ? [42] : [], 1, [parent]));
        }).Add(g => g.AllowGrouping, true).Add(g => g.Columns, columns));
        await grid.InvokeAsync(() => grid.Instance.GroupByAsync("A"));
        await grid.InvokeAsync(() => grid.Instance.GroupByAsync("B"));
        Assert.Equal("false", grid.Find(".omni-grid-group-toggle").GetAttribute("aria-expanded"));
        grid.Find(".omni-grid-group-toggle").Click();
        Assert.Equal("X", Assert.Single(Assert.Single(last!.ExpandedGroupPaths)));
        Assert.Equal("1", grid.Find(".omni-grid-group-count").TextContent);
        grid.FindAll(".omni-grid-group-toggle")[1].Click();
        Assert.Equal(new object[] { "X", 7 }, last.ExpandedGroupPaths[1]);
        Assert.Contains("42", grid.Find("tbody").TextContent);
        grid.Find(".omni-grid-group-toggle").Click();
        Assert.Empty(last.ExpandedGroupPaths);
        Assert.Single(grid.FindAll(".omni-grid-group-toggle"));
    }

    [Fact]
    public async Task ExportFormattedXlsxAsync_NestedGroups_WritesOutlineFormatsAndHeaderColors()
    {
        RenderFragment columns = b =>
        {
            for (int i = 0; i < 3; i++)
            {
                int col = i;
                b.OpenComponent<OmniDataGridColumn<int>>(0);
                b.SetKey(i);
                b.AddAttribute(1, "Title", $"C{i}");
                b.AddAttribute(2, "Property", (Func<int, object>)(x => col == 0 ? 1 : x));
                b.CloseComponent();
            }
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 }).Add(g => g.Columns, columns));
        var options = new GridXlsxOptions
        {
            GroupColumns = [0, 1],
            SumColumns = [2],
            HeaderBackground = "104070",
            NumberFormats = new Dictionary<int, string> { [2] = "0.000" }
        };
        using var stream = new MemoryStream();
        await grid.InvokeAsync(() => grid.Instance.ExportFormattedXlsxAsync(stream, options));
        stream.Position = 0;
        using var archive = new System.IO.Compression.ZipArchive(stream);
        using var sheet = archive.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = System.Xml.Linq.XElement.Load(sheet);
        var ns = xml.Name.Namespace;
        Assert.Equal(new[] { 0, 2, 1, 2, 1, 0, 0 }, xml.Descendants(ns + "row").Select(r => (int?)r.Attribute("outlineLevel") ?? 0));
        Assert.Equal(new[] { "1", "2", "3", "3" }, xml.Descendants(ns + "c").Where(cell =>
            (string?)cell.Attribute("s") == "6").Select(cell => cell.Value));
        using var styles = archive.GetEntry("xl/styles.xml")!.Open();
        var styleXml = System.Xml.Linq.XElement.Load(styles);
        Assert.Contains("FF104070", styleXml.ToString());
        Assert.Contains("0.000", styleXml.ToString());
    }

    [Fact]
    public async Task FilterCountsProvider_PagedKeys_ExcludesOwnFilterAndRestoresTypedKey()
    {
        var seen = new List<GridState<int>>();
        ValueTask<OmniItemsPage<GridFilterOption>> Load(GridState<int> state, OmniItemsRequest request, CancellationToken token)
        {
            seen.Add(state);
            return new(new OmniItemsPage<GridFilterOption>([new(request.Skip + 1, 35, "Unit")], 20));
        }
        RenderFragment columns = b =>
        {
            b.OpenComponent<OmniDataGridColumn<int>>(0);
            b.AddAttribute(1, "PropertyName", "N");
            b.AddAttribute(2, "Property", (Func<int, object>)(x => x));
            b.AddAttribute(3, "Filterable", true);
            b.AddAttribute(4, "DistinctFilter", true);
            b.AddAttribute(5, "FilterCountsProvider", (Func<GridState<int>, OmniItemsRequest, CancellationToken,
                ValueTask<OmniItemsPage<GridFilterOption>>>)Load);
            b.AddAttribute(6, "ParseFilterKey", (Func<string, object>)(value => int.Parse(value)));
            b.CloseComponent();
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.AllowColumnFilter, true).Add(g => g.Columns, columns));
        var filter = grid.FindComponent<OmniMultiSelect<object>>();
        await grid.InvokeAsync(() => filter.Instance.ValueChanged.InvokeAsync(new object[] { 2 }));
        var layout = grid.Instance.CaptureViewState();
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(layout));
        Assert.Equal(2, Assert.Single(filter.Instance.Value!));
        Assert.NotNull(grid.Find("th[data-filtered]"));
        var option = Assert.Single((await filter.Instance.ItemsProvider!(new(null, 1, 1), CancellationToken.None)).Items);
        Assert.Equal(2, filter.Instance.ValueSelector!(option));
        Assert.Equal("Unit (35)", filter.Instance.TextSelector!(option));
        Assert.Empty(seen.Last().Filters);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await filter.Instance.ItemsProvider!(new(null, 0, 1), new CancellationToken(true)));
    }

    [Fact]
    public void CellFormat_ExtremePercent_ClampsBarsAndEscapesIndicators()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { -1, 200 })
            .Add(g => g.Columns, Column(ColumnFilterType.Number))
            .Add(g => g.RowTone, _ => GridTone.Positive)
            .Add(g => g.CellFormat, (x, _) => new GridCellFormat(GridTone.Negative, x, "<em>low</em>")));
        Assert.Equal(2, grid.FindAll("tr[data-tone=positive] td[data-tone=negative]").Count);
        Assert.Equal(new[] { "inline-size:0%", "inline-size:100%" },
            grid.FindAll(".omni-grid-bar").Select(bar => bar.GetAttribute("style")));
        Assert.Empty(grid.FindAll(".omni-grid-indicator em"));
        Assert.Equal("<em>low</em>", grid.Find(".omni-grid-indicator").TextContent);
    }

    [Fact]
    public async Task ExportPdfAsync_GroupedPages_RepeatsHeadersAndSumsAllRows()
    {
        RenderFragment columns = b =>
        {
            b.OpenComponent<OmniDataGridColumn<int>>(0);
            b.AddAttribute(1, "Title", "Categoria");
            b.AddAttribute(2, "Property", (Func<int, object>)(x => x <= 60 ? "Café (A)" : "Chá"));
            b.CloseComponent();
            b.OpenComponent<OmniDataGridColumn<int>>(3);
            b.AddAttribute(4, "Title", "Valor");
            b.AddAttribute(5, "Property", (Func<int, object>)(x => x / 10m));
            b.CloseComponent();
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, Enumerable.Range(1, 100).ToArray())
            .Add(g => g.AllowPaging, true).Add(g => g.PageSize, 5).Add(g => g.Columns, columns));
        using var stream = new MemoryStream();
        var options = new GridPdfOptions("Vendas")
        {
            GroupColumn = 0,
            SumColumns = [1],
            Culture = System.Globalization.CultureInfo.InvariantCulture,
            Formats = new Dictionary<int, string> { [1] = "N2" }
        };
        await grid.InvokeAsync(() => grid.Instance.ExportPdfAsync(stream, options));
        string pdf = System.Text.Encoding.ASCII.GetString(stream.ToArray());
        static string Hex(string value) => Convert.ToHexString(System.Text.Encoding.Latin1.GetBytes(value));
        Assert.True(pdf.Split(Hex("Categoria")).Length > 3);
        foreach (var expected in new[] { "Café (A)", "Chá", "183.00", "322.00", "505.00" })
            Assert.Contains(Hex(expected), pdf);
        stream.SetLength(0);
        await Assert.ThrowsAsync<ArgumentException>(() => grid.Instance.ExportPdfAsync(stream, options with { GroupColumn = 1 }, Xunit.TestContext.Current.CancellationToken));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => grid.Instance.ExportPdfAsync(stream, options, new CancellationToken(true)));
        Assert.Equal(0, stream.Length);
    }

    [Fact]
    public async Task FilterBuilder_NestedLogic_CountsConditionsAndClearsOnlyAdvancedQuery()
    {
        var schema = DataFilterSchema<string>.Create(b => b.Field(x => x.Length));
        var query = schema.Query(q => q.Group(FilterLogic.Or, group => group
            .Condition(x => x.Length, FilterOperator.Equals, 1)
            .Group(FilterLogic.And, nested => nested
                .Condition(x => x.Length, FilterOperator.Equals, 3)
                .Condition(x => x.Length, FilterOperator.Equals, 3))));
        var grid = Render<OmniDataGrid<string>>(p => p.Add(g => g.Data, new[] { "a", "bb", "ccc" })
            .Add(g => g.FilterSchema, schema).Add(g => g.ShowFilterBuilder, true).Add(g => g.AdvancedFilter, query));
        Assert.Contains("(3)", grid.Find(".omni-grid-builder summary").TextContent);
        Assert.Equal(2, grid.FindAll("tbody tr").Count);
        await grid.Find(".omni-grid-clear-advanced").ClickAsync(new());
        Assert.Empty(grid.FindAll(".omni-grid-clear-advanced"));
        Assert.Equal(3, grid.FindAll("tbody tr").Count);
    }

    [Fact]
    public async Task ExportPdfAsync_WideUnicodeReport_RepeatsKeyAndEmbedsFont()
    {
        RenderFragment columns = builder =>
        {
            for (int i = 0; i < 15; i++)
            {
                var index = i;
                builder.OpenComponent<OmniDataGridColumn<int>>(0);
                builder.AddAttribute(1, "Title", $"C{index}");
                builder.AddAttribute(2, "Property", (Func<int, object>)(x => index == 0 ? "Δοκιμή" : x));
                builder.CloseComponent();
            }
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 }).Add(g => g.Columns, columns));
        using var stream = new MemoryStream();
        var options = new GridPdfOptions("Vendas") { GroupColumn = 0, SumColumns = [14] };
        await Assert.ThrowsAsync<System.Text.EncoderFallbackException>(() =>
            grid.Instance.ExportPdfAsync(stream, options, Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(0, stream.Length);
        var path = new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "consola.ttf"),
            "/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf", "/System/Library/Fonts/Monaco.ttf" }.FirstOrDefault(File.Exists);
        Assert.SkipWhen(path is null, "Requires a local monospace TrueType font.");
        var bytes = await File.ReadAllBytesAsync(path!, Xunit.TestContext.Current.CancellationToken);
        await grid.InvokeAsync(() => grid.Instance.ExportPdfAsync(stream, options with { TrueTypeFont = bytes }));
        var pdf = System.Text.Encoding.ASCII.GetString(stream.ToArray());
        Assert.Contains("/Count 2", pdf);
        Assert.Contains("/FontFile2", pdf);
        Assert.Contains("<0394>", pdf);
    }

    [Fact]
    public void Matches_LargeDecimalAndInteger_PreservesExactBoundaries()
    {
        const decimal amount = 9007199254740992.01m;
        Assert.False(DataFilterEvaluator.Matches(amount, FilterOperator.Equals, amount + .01m));
        Assert.True(DataFilterEvaluator.Matches(amount, FilterOperator.LessThan, amount + .01m));
        Assert.False(DataFilterEvaluator.Matches(amount, FilterOperator.Between, amount + .01m, amount + 1m));
        Assert.False(DataFilterEvaluator.Matches(9007199254740992L, FilterOperator.Equals, 9007199254740993L));
    }

    [Fact]
    public async Task CaptureQuery_DefaultRangeAndExport_SharesCriteriaWithoutExposingColumnState()
    {
        var requests = new List<GridState<int>>();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.DataProvider, (state, _) =>
        {
            requests.Add(state);
            return ValueTask.FromResult(new GridLoadResult<int>([3], 1));
        }).Add(g => g.AllowColumnFilter, true).Add(g => g.Columns, Column(ColumnFilterType.Number)));
        await grid.InvokeAsync(() => grid.Instance.ApplyViewStateAsync(grid.Instance.CaptureViewState() with
        {
            Search = "  token  ",
            Filters = [new("N", FilterOperator.Between, "2", "4")]
        }));
        var query = grid.Instance.CaptureQuery(5, 10);
        Assert.Equal(5, query.Skip);
        Assert.Equal("token", query.Search);
        Assert.Equal(4m, Assert.Single(query.Filters).SecondValue);
        Assert.Equal(query.Filters, requests.Last().Filters);
        Assert.Throws<NotSupportedException>(() => ((IList<FilterDescriptor>)query.Filters).Clear());
        using var stream = new MemoryStream();
        await grid.InvokeAsync(() => grid.Instance.ExportXlsxAsync(stream));
        Assert.Equal(query.Filters, requests.Last().Filters);
        Assert.Equal(0, requests.Last().Skip);
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.Instance.CaptureQuery(0, -1));
    }

    [Fact]
    public void ServerTotals_MutatedProviderDictionary_RetainsCompletedSnapshot()
    {
        var totals = new Dictionary<string, object?> { ["N"] = 777m };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.DataProvider, (_, _) =>
            ValueTask.FromResult(new GridLoadResult<int>([1], 1, Aggregates: totals)))
            .Add(g => g.Columns, Column(ColumnFilterType.Number)).Add(g => g.ShowAggregateRow, true));
        grid.WaitForAssertion(() => Assert.Contains("777", grid.Find("tfoot").TextContent));
        totals.Clear();
        grid.Render();
        Assert.Contains("777", grid.Find("tfoot").TextContent);
    }

    [Fact]
    public async Task ResetColumnWidthAsync_UserOverride_RestoresDeclaredWidthAndIgnoresInvalidIndex()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1 })
            .Add(g => g.Columns, GridColumnWindowTests.Columns("7rem", 2)).Add(g => g.AllowColumnResize, true));
        await grid.InvokeAsync(() => grid.Instance.OnColumnResized(0, 160));
        await grid.InvokeAsync(() => grid.Instance.ResetColumnWidthAsync(-1));
        Assert.Equal("160px", grid.Instance.CaptureViewState().Columns[0].Width);
        await grid.InvokeAsync(() => grid.Instance.ResetColumnWidthAsync(0));
        Assert.Equal("7rem", grid.Instance.CaptureViewState().Columns[0].Width);
    }

    [Fact]
    public async Task CopyPersonalViewAsync_PrivateCriteria_CopiesOriginalLayoutOnlyByDefault()
    {
        IReadOnlyList<GridPersonalView> result = [];
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1 })
            .Add(g => g.Columns, Column(ColumnFilterType.Number)).Add(g => g.PersonalViewsChanged, value => result = value));
        var original = new GridPersonalView(Guid.NewGuid(), "Plan", grid.Instance.CaptureViewState() with
        {
            Search = "private",
            PageIndex = 3,
            Filters = [new("N", FilterOperator.Equals, "1")]
        }, true);
        grid.Render(p => p.Add(g => g.PersonalViews, new[] { original }));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.CopyPersonalViewAsync(original.Id, "plan")));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SavePersonalViewAsync("a\nb", false)));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.CopyPersonalViewAsync(original.Id, "Team")));
        var copy = result.Last();
        Assert.NotEqual(original.Id, copy.Id);
        Assert.Equal(original.Layout.Columns, copy.Layout.Columns);
        Assert.Null(copy.Layout.Search);
        Assert.Null(copy.Layout.PageIndex);
        Assert.Empty(copy.Layout.Filters);
        Assert.False(copy.Favorite);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.CopyPersonalViewAsync(original.Id, "Full", true)));
        Assert.Equal("private", result.Last().Layout.Search);
        Assert.Single(result.Last().Layout.Filters);
    }
}
