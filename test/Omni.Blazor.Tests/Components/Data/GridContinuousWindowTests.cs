using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class GridContinuousWindowTests : TestContextBase
{
    private readonly List<GridState<int>> _requests = [];

    private static GridLoadResult<int> Page(GridState<int> state, int total = 1_000_000) =>
        new(Enumerable.Range(state.Skip, Math.Clamp(total - state.Skip, 0, state.Top)).ToArray(), total);

    private ValueTask<GridLoadResult<int>> LoadAsync(GridState<int> state, CancellationToken token)
    {
        _requests.Add(state);
        return ValueTask.FromResult(Page(state));
    }

    private IRenderedComponent<OmniDataGrid<int>> Grid(GridDataProvider<int> provider) =>
        Render<OmniDataGrid<int>>(p => p
            .Add(g => g.Virtualize, true).Add(g => g.RemoteVirtualize, true)
            .Add(g => g.KeySelector, n => n).Add(g => g.AllowMultiSelection, true)
            .Add(g => g.AllowSearch, true).Add(g => g.DebounceMs, 0)
            .Add(g => g.DataProvider, provider));

    [Theory]
    [InlineData(0, 21)]
    [InlineData(4, 5)]
    public async Task GridRowsChanged_SmallSteps_BoundsRequestsAndPrefetch(int overscan, int expected)
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Virtualize, true)
            .Add(g => g.RemoteVirtualize, true).Add(g => g.OverscanCount, overscan)
            .Add(g => g.DataProvider, LoadAsync));
        _requests.Clear();
        for (int first = 100; first <= 120; first++)
            await cut.Instance.GridRowsChanged(1, 1, first, 10, 44);

        Assert.Equal(expected, _requests.Count);
        Assert.All(_requests, request => Assert.Equal(10 + 2 * overscan, request.Top));
        Assert.NotNull(cut.Find("tr[data-remote-index='129']"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Keyboard_EndAndHome_FocusesAbsoluteRowsAndRespectsSelectionMode(bool followsFocus)
    {
        int selected = -1;
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Virtualize, true)
            .Add(g => g.RemoteVirtualize, true).Add(g => g.AllowKeyboardNavigation, true)
            .Add(g => g.KeySelector, n => n).Add(g => g.SelectionFollowsFocus, followsFocus)
            .Add(g => g.SelectedItem, -1).Add(g => g.SelectedItemChanged, value => selected = value)
            .Add(g => g.RowSelectable, n => n != 999_999).Add(g => g.DataProvider, LoadAsync));
        await cut.Instance.GridRowsChanged(1, 1, 0, 10, 44);
        await cut.Find("tr[data-remote-index='0']").TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "End" });

        var last = cut.Find("tr[data-remote-index='999998']");
        Assert.Equal("0", last.GetAttribute("tabindex"));
        Assert.Equal("true", cut.Find("tr[data-remote-index='999999']").GetAttribute("aria-disabled"));
        Assert.Equal(followsFocus ? 999_998 : -1, selected);
        await last.TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Enter" });
        Assert.Equal(999_998, selected);
        Assert.Equal("true", last.GetAttribute("aria-selected"));

        await last.TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Home" });
        Assert.Equal("0", cut.Find("tr[data-remote-index='0']").GetAttribute("tabindex"));
        Assert.Equal(followsFocus ? 0 : 999_998, selected);
        Assert.Equal(3, _requests.Count);
    }

    [Fact]
    public async Task Keyboard_ArrowAcrossBoundary_LoadsOneWindowAndKeepsSingleTabStop()
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Virtualize, true)
            .Add(g => g.RemoteVirtualize, true).Add(g => g.AllowKeyboardNavigation, true)
            .Add(g => g.KeySelector, n => n).Add(g => g.DataProvider, LoadAsync));
        await cut.Instance.GridRowsChanged(1, 1, 100, 10, 44);
        await cut.Find("tr[data-remote-index='113']").TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "ArrowDown" });
        Assert.Equal("114", cut.Find("tr[tabindex='0']").GetAttribute("data-remote-index"));
        Assert.Single(cut.FindAll("tr[tabindex='0']"));
        Assert.Equal(3, _requests.Count);
    }

    [Fact]
    public async Task Keyboard_NewViewport_UsesInteriorRowInsteadOfClippedLeadingRow()
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Virtualize, true)
            .Add(g => g.RemoteVirtualize, true).Add(g => g.AllowKeyboardNavigation, true)
            .Add(g => g.KeySelector, n => n).Add(g => g.DataProvider, LoadAsync));
        await cut.Instance.GridRowsChanged(1, 1, 500_000, 6, 55);
        Assert.Equal("500001", cut.Find("tr[tabindex='0']").GetAttribute("data-remote-index"));
    }

    [Fact]
    public async Task Keyboard_HomeDuringPendingEnd_CancelsObsoleteNavigation()
    {
        var pending = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken previous = default;
        ValueTask<GridLoadResult<int>> Load(GridState<int> state, CancellationToken token)
        {
            if (state.Skip == 0) return LoadAsync(state, token);
            previous = token;
            return new(pending.Task);
        }

        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Virtualize, true)
            .Add(g => g.RemoteVirtualize, true).Add(g => g.AllowKeyboardNavigation, true)
            .Add(g => g.KeySelector, n => n).Add(g => g.DataProvider, Load));
        var first = cut.Find("tr[data-remote-index='0']");
        var end = first.TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "End" });
        cut.WaitForAssertion(() => Assert.True(previous.CanBeCanceled));
        try
        {
            await first.TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Home" });
            Assert.True(previous.IsCancellationRequested);
        }
        finally
        {
            pending.TrySetException(new HttpRequestException("Late response"));
            await end;
        }
        Assert.Equal("0", first.GetAttribute("tabindex"));
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Equal("false", cut.Find(".omni-grid").GetAttribute("aria-busy"));
    }

    [Fact]
    public async Task GridRowsChanged_PendingOverscan_ReusesRequest()
    {
        int calls = 0;
        var pending = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Grid((state, token) =>
        {
            if (state.Skip == 0) return LoadAsync(state, token);
            calls++;
            return new(pending.Task);
        });
        var first = cut.Instance.GridRowsChanged(1, 1, 100, 10, 44);
        cut.WaitForAssertion(() => Assert.Equal(1, calls));
        var next = cut.Instance.GridRowsChanged(1, 1, 103, 10, 44);
        pending.SetResult(new GridLoadResult<int>(Enumerable.Range(96, 18).ToArray(), 1000));
        await Task.WhenAll(first, next);
        Assert.Equal(1, calls);
        Assert.NotNull(cut.Find("tr[data-remote-index='112']"));
    }

    [Fact]
    public void Render_LazyHierarchy_RejectsRemoteModeBeforeRequest()
    {
        Assert.Throws<InvalidOperationException>(() => Render<OmniDataGrid<int>>(p => p
            .Add(g => g.Virtualize, true).Add(g => g.RemoteVirtualize, true)
            .Add(g => g.KeySelector, n => n)
            .Add(g => g.ChildrenProvider, (_, _) => ValueTask.FromResult<IReadOnlyList<int>>([]))
            .Add(g => g.DataProvider, LoadAsync)));
        Assert.Empty(_requests);
    }

    [Fact]
    public void Render_Details_RejectsRemoteModeBeforeRequest()
    {
        Assert.Throws<InvalidOperationException>(() => Render<OmniDataGrid<int>>(p => p
            .Add(g => g.Virtualize, true).Add(g => g.RemoteVirtualize, true)
            .Add(g => g.DetailTemplate, n => builder => builder.AddContent(0, n))
            .Add(g => g.DataProvider, LoadAsync)));
        Assert.Empty(_requests);
    }

    [Fact]
    public void Render_Hierarchy_RejectsRemoteModeBeforeRequest()
    {
        Assert.Throws<InvalidOperationException>(() => Render<OmniDataGrid<int>>(p => p
            .Add(g => g.Virtualize, true).Add(g => g.RemoteVirtualize, true)
            .Add(g => g.Children, _ => Array.Empty<int>()).Add(g => g.DataProvider, LoadAsync)));
        Assert.Empty(_requests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ApplyQuery_PendingScroll_CancelsAndRestartsAtZero(bool sort)
    {
        var pending = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken previous = default;
        ValueTask<GridLoadResult<int>> Load(GridState<int> state, CancellationToken token)
        {
            if (state.Skip == 0) return LoadAsync(state, token);
            previous = token;
            return new(pending.Task);
        }

        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(g => g.Virtualize, true).Add(g => g.RemoteVirtualize, true)
            .Add(g => g.AllowSorting, true).Add(g => g.AllowColumnFilter, true)
            .Add(g => g.DebounceMs, 0).Add(g => g.DataProvider, Load)
            .Add(g => g.Columns, builder =>
            {
                builder.OpenComponent<OmniDataGridColumn<int>>(0);
                builder.AddAttribute(1, "Title", "Item");
                builder.AddAttribute(2, "PropertyName", "Id");
                builder.AddAttribute(3, "Property", (Func<int, object?>)(item => item));
                builder.AddAttribute(4, "Filterable", true);
                builder.CloseComponent();
            }));
        var old = cut.Instance.GridRowsChanged(1, 1, 100, 10, 44);
        cut.WaitForAssertion(() => Assert.True(previous.CanBeCanceled));
        try
        {
            if (sort) await cut.Find("thead th").ClickAsync(new());
            else await cut.Find(".omni-grid-filter-row input").InputAsync("42");
            Assert.True(previous.IsCancellationRequested);
        }
        finally
        {
            pending.TrySetResult(new GridLoadResult<int>([99], 1));
            await old;
        }

        if (sort) Assert.Single(_requests.Last().Sort);
        else Assert.Single(_requests.Last().Filters);
        Assert.Equal(0, _requests.Last().Skip);
        Assert.Equal("1000002", cut.Find("table").GetAttribute("aria-rowcount"));
    }

    [Fact]
    public async Task GridRowsChanged_DuplicateKeys_ReportsFailureWithoutReplacingWindow()
    {
        var cut = Grid((state, token) => state.Skip == 0
            ? LoadAsync(state, token)
            : ValueTask.FromResult(new GridLoadResult<int>(Enumerable.Repeat(42, state.Top).ToArray(), 500)));

        await cut.Instance.GridRowsChanged(1, 1, 300, 10, 44);

        Assert.Single(cut.FindAll("[role=alert]"));
        Assert.NotNull(cut.Find("tr[data-remote-index='0']"));
        Assert.Empty(cut.FindAll("tr[data-remote-index='300']"));
    }

    [Fact]
    public async Task GridRowsChanged_TotalShrinks_UsesCorrectedOffsetAndCount()
    {
        var cut = Grid((state, token) => state.Skip == 0
            ? LoadAsync(state, token)
            : ValueTask.FromResult(Page(state, 45)));

        await cut.Instance.GridRowsChanged(1, 1, 300, 10, 44);

        Assert.Equal("46", cut.Find("table").GetAttribute("aria-rowcount"));
        Assert.Equal("46", cut.Find("tr[data-remote-index='44']").GetAttribute("aria-rowindex"));
        Assert.Empty(cut.FindAll("tr[data-remote-index='300']"));
    }

    [Fact]
    public async Task GridRowsChanged_ReturnAfterFailure_ClearsObsoleteAlertWithoutReload()
    {
        var cut = Grid((state, token) => state.Skip == 0
            ? LoadAsync(state, token)
            : ValueTask.FromException<GridLoadResult<int>>(new HttpRequestException("Unavailable")));
        await cut.Instance.GridRowsChanged(1, 1, 500_000, 10, 44);
        Assert.Single(cut.FindAll("[role=alert]"));
        Assert.StartsWith("height:0px", cut.Find("tbody tr[aria-hidden=true]").GetAttribute("style"));

        await cut.Instance.GridRowsChanged(1, 1, 0, 10, 44);

        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Single(_requests);
        Assert.NotNull(cut.Find("tr[data-remote-index='0']"));
    }

    [Fact]
    public async Task GridRowsChanged_IncompleteResponse_PreservesRowsAndRetries()
    {
        bool fail = true;
        var cut = Grid((state, token) => state.Skip > 0 && fail
            ? ValueTask.FromResult(new GridLoadResult<int>([], 500))
            : LoadAsync(state, token));
        await cut.Instance.GridRowsChanged(1, 1, 300, 10, 44);
        Assert.NotNull(cut.Find("tr[data-remote-index='0']"));
        fail = false;
        await cut.Find("[role=alert] button").ClickAsync(new());
        Assert.NotNull(cut.Find("tr[data-remote-index='300']"));
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    [Fact]
    public async Task GridRowsChanged_Overscan_ReusesWindowUntilVisibleRangeLeavesIt()
    {
        var cut = Grid(LoadAsync);
        Assert.Equal(32, Assert.Single(_requests).Top);
        await cut.Instance.GridRowsChanged(1, 1, 500_000, 10, 44);
        Assert.Equal(499_996, _requests.Last().Skip);
        Assert.Equal(18, _requests.Last().Top);
        Assert.Equal(18, cut.FindAll("tr[data-remote-index]").Count);
        Assert.False(cut.Instance.DataLimitReached);
        await cut.Instance.GridRowsChanged(1, 1, 500_004, 10, 44);
        Assert.Equal(2, _requests.Count);
        await cut.Instance.GridRowsChanged(1, 1, 999_990, 10, 44);
        Assert.NotNull(cut.Find("tr[data-remote-index='999999']"));
        Assert.Equal(3, _requests.Count);
    }

    [Theory]
    [InlineData("scroll")]
    [InlineData("return")]
    [InlineData("search")]
    [InlineData("dispose")]
    public async Task GridRowsChanged_LateFailure_CannotReplaceCurrentRows(string action)
    {
        var pending = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken previous = default;
        var cut = Grid((state, token) =>
        {
            if (state.Skip != 96) return LoadAsync(state, token);
            previous = token;
            return new(pending.Task);
        });
        var old = cut.Instance.GridRowsChanged(1, 1, 100, 10, 44);
        cut.WaitForAssertion(() => Assert.True(previous.CanBeCanceled));
        try
        {
            if (action == "dispose") await cut.InvokeAsync(cut.Instance.Dispose);
            else if (action == "search") cut.Find("input.omni-grid-search, .omni-grid-search input").Input("novo");
            else await cut.Instance.GridRowsChanged(1, 1, action == "return" ? 0 : 300, 10, 44);
            Assert.True(previous.IsCancellationRequested);
        }
        finally
        {
            pending.TrySetException(new InvalidOperationException("obsolete"));
            await old;
        }

        if (action == "dispose") return;
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.NotNull(cut.Find(action == "scroll" ? "tr[data-remote-index='300']" : "tr[data-remote-index='0']"));
        if (action == "search")
        {
            Assert.Equal("novo", _requests.Last().Search);
            int count = _requests.Count;
            await cut.Instance.GridRowsChanged(1, 1, 700, 10, 44);
            Assert.Equal(count, _requests.Count);
        }
    }

    [Fact]
    public void Render_DefaultVirtualization_RetainsUnpagedLimit()
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Virtualize, true)
            .Add(g => g.MaxUnpagedItems, 64).Add(g => g.DataProvider, LoadAsync));
        Assert.True(cut.Instance.DataLimitReached);
        Assert.Equal(64, Assert.Single(_requests).Top);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Render_StructuralRows_RejectsIncompatibleRemoteMode(bool grouping)
    {
        Assert.Throws<InvalidOperationException>(() => Render<OmniDataGrid<int>>(p => p
            .Add(g => g.Virtualize, true).Add(g => g.RemoteVirtualize, true)
            .Add(g => g.AllowGrouping, grouping).Add(g => g.AllowCellRange, !grouping)
            .Add(g => g.DataProvider, LoadAsync)));
        Assert.Empty(_requests);
    }
}
