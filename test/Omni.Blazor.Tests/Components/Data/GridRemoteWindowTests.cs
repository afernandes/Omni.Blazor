using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class GridRemoteWindowTests : TestContextBase
{
    private static RenderFragment Columns(int count) => builder =>
    {
        for (var index = 0; index < count; index++)
        {
            builder.OpenComponent<OmniDataGridColumn<int>>(0);
            builder.SetKey(index);
            builder.AddAttribute(1, "Title", $"Campo {index}");
            builder.AddAttribute(2, "Property", (Func<int, object?>)(value => value));
            builder.AddAttribute(3, "Filterable", true);
            builder.CloseComponent();
        }
    };

    [Fact]
    public void OnParametersSetAsync_LocalDataAfterProviderError_RemovesRetryAlert()
    {
        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.DataProvider, (_, _) =>
                ValueTask.FromException<GridLoadResult<int>>(new InvalidOperationException("Offline"))));
        Assert.NotEmpty(cut.FindAll(".omni-grid-feedback"));

        cut.Render(p => p.Add(c => c.DataProvider, (GridDataProvider<int>?)null)
            .Add(c => c.Data, new[] { 42 }));

        Assert.Empty(cut.FindAll(".omni-grid-feedback"));
        Assert.Equal("42", cut.Find("tbody td").TextContent.Trim());
    }

    [Fact]
    public async Task RefreshAsync_CancellationStartsAnotherRefresh_OnlyLatestCallsProvider()
    {
        var pending = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var hold = false;
        CancellationToken captured = default;
        ValueTask<GridLoadResult<int>> Load(GridState<int> state, CancellationToken token)
        {
            captured = token;
            return hold ? new(pending.Task) : ValueTask.FromResult(new GridLoadResult<int>([++calls], 1));
        }

        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.DataProvider, Load));
        var before = calls;
        hold = true;
        var first = cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        cut.WaitForAssertion(() => Assert.Equal("true", cut.Find(".omni-grid").GetAttribute("aria-busy")));
        hold = false;
        Task? nested = null;
        using var registration = captured.Register(() => nested = cut.Instance.RefreshAsync());
        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        pending.SetResult(new([99], 1));
        await first;
        Assert.NotNull(nested);
        await nested;

        Assert.Equal(before + 1, calls);
        Assert.Equal("false", cut.Find(".omni-grid").GetAttribute("aria-busy"));
        Assert.Equal(calls.ToString(), cut.Find("tbody td").TextContent.Trim());
    }

    [Fact]
    public async Task RefreshAsync_CurrentProviderFails_PropagatesAndAllowsRetry()
    {
        var offline = false;
        var failure = new InvalidOperationException("Offline");
        var errors = new List<Exception>();
        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.DataLoadFailed, errors.Add)
            .Add(c => c.DataProvider, (_, _) => offline
                ? ValueTask.FromException<GridLoadResult<int>>(failure)
                : ValueTask.FromResult(new GridLoadResult<int>([42], 1))));

        offline = true;
        var reported = await Assert.ThrowsAsync<InvalidOperationException>(
            () => cut.InvokeAsync(() => cut.Instance.RefreshAsync()));

        Assert.Same(failure, reported);
        Assert.Same(failure, Assert.Single(errors));
        Assert.Equal("false", cut.Find(".omni-grid").GetAttribute("aria-busy"));
        Assert.DoesNotContain("42", cut.Find("tbody").TextContent);
        offline = false;
        await cut.Find(".omni-grid-feedback button").ClickAsync(new());
        Assert.Empty(cut.FindAll(".omni-grid-feedback"));
        Assert.Equal("42", cut.Find("tbody td").TextContent.Trim());
    }

    [Fact]
    public async Task DisposeAsync_ProviderFailsAfterDisposal_SuppressesFailureAndFurtherRenders()
    {
        var pending = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var errors = new List<Exception>();
        CancellationToken captured = default;
        var hold = false;
        ValueTask<GridLoadResult<int>> Load(GridState<int> state, CancellationToken token)
        {
            captured = token;
            return hold ? new(pending.Task) : ValueTask.FromResult(new GridLoadResult<int>([1], 1));
        }

        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.DataLoadFailed, errors.Add)
            .Add(c => c.DataProvider, Load));
        hold = true;
        var refresh = cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        cut.WaitForAssertion(() => Assert.Equal("true", cut.Find(".omni-grid").GetAttribute("aria-busy")));

        await cut.Instance.DisposeAsync();
        var renders = cut.RenderCount;
        pending.SetException(new InvalidOperationException("Late failure"));
        await refresh;

        Assert.True(captured.IsCancellationRequested);
        Assert.Empty(errors);
        Assert.Equal(renders, cut.RenderCount);
    }

    [Fact]
    public async Task Search_DebounceCompletes_LoadsCurrentQueryAndReleasesBusyState()
    {
        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.AllowSearch, true)
            .Add(c => c.DebounceMs, 10)
            .Add(c => c.DataProvider, (state, _) =>
                ValueTask.FromResult(new GridLoadResult<int>([state.Search == "42" ? 42 : 1], 1))));

        await cut.Find(".omni-grid-search input").InputAsync("42");

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("42", cut.Find("tbody td").TextContent.Trim());
            Assert.Equal("false", cut.Find(".omni-grid").GetAttribute("aria-busy"));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefreshAsync_SwitchToLocalData_RejectsLateRemoteCompletion(bool fails)
    {
        var pending = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken captured = default;
        var hold = false;
        var errors = 0;
        ValueTask<GridLoadResult<int>> Load(GridState<int> state, CancellationToken token)
        {
            captured = token;
            return hold ? new(pending.Task) : ValueTask.FromResult(new GridLoadResult<int>([1], 1));
        }

        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.DataProvider, Load)
            .Add(c => c.DataLoadFailed, _ => errors++));
        hold = true;
        var refresh = cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        cut.WaitForAssertion(() => Assert.Equal("true", cut.Find(".omni-grid").GetAttribute("aria-busy")));

        cut.Render(p => p.Add(c => c.DataProvider, (GridDataProvider<int>?)null)
            .Add(c => c.Data, new[] { 42 }));
        var busy = cut.Find(".omni-grid").GetAttribute("aria-busy");
        if (fails)
            pending.SetException(new InvalidOperationException("Late failure"));
        else
            pending.SetResult(new([99], 1));
        await refresh;

        Assert.Equal("42", cut.Find("tbody td").TextContent.Trim());
        Assert.True(captured.IsCancellationRequested);
        Assert.Equal("false", busy);
        Assert.Equal(0, errors);
        Assert.Empty(cut.FindAll(".omni-grid-feedback"));
    }

    [Theory]
    [InlineData(".omni-grid-search input")]
    [InlineData(".omni-grid-filter-row input")]
    public async Task Page_FilterChangedDuringRequest_InvalidatesPageBeforeDebounce(string selector)
    {
        var pending = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken captured = default;
        ValueTask<GridLoadResult<int>> Load(GridState<int> state, CancellationToken token)
        {
            if (state.Skip == 0)
                return ValueTask.FromResult(new GridLoadResult<int>([1], 2));
            captured = token;
            return new(pending.Task);
        }

        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.DataProvider, Load)
            .Add(c => c.AllowSearch, true)
            .Add(c => c.AllowColumnFilter, true)
            .Add(c => c.DebounceMs, 60_000)
            .Add(c => c.PageSize, 1));
        var next = cut.FindAll(".omni-grid-pager button").Last().ClickAsync(new());
        cut.WaitForAssertion(() => Assert.True(captured.CanBeCanceled));

        await cut.Find(selector).InputAsync("1");
        pending.SetResult(new([2], 2));
        await next;

        Assert.True(captured.IsCancellationRequested);
        Assert.DoesNotContain("2", cut.Find("tbody").TextContent);
        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        Assert.Contains("1 / 2", cut.Find(".omni-grid-pager").TextContent);
        Assert.Equal("1", cut.Find("tbody td").TextContent.Trim());
    }

    [Fact]
    public async Task RefreshAsync_DisposedGrid_DoesNotRestartProvider()
    {
        var calls = 0;
        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.DataProvider, (_, _) => ValueTask.FromResult(new GridLoadResult<int>([++calls], 1))));

        var before = calls;
        cut.Instance.Dispose();
        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());

        Assert.Equal(before, calls);
    }

    [Theory]
    [InlineData(1_000, 1)]
    [InlineData(10_000, 1)]
    [InlineData(100_000, 1)]
    [InlineData(1_000_000, 100)]
    public async Task Page_LargeRemoteDataset_RequestsOnlyVisibleWindow(int total, int columns)
    {
        var requests = new List<GridState<int>>();
        ValueTask<GridLoadResult<int>> Load(GridState<int> state, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            requests.Add(state);
            return ValueTask.FromResult(new GridLoadResult<int>(
                Enumerable.Range(state.Skip, state.Top).ToArray(), total));
        }

        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(columns))
            .Add(c => c.DataProvider, Load)
            .Add(c => c.PageSize, 10));
        Assert.Equal(10, cut.FindAll("tbody tr").Count);
        await cut.FindAll(".omni-grid-pager button").Last().ClickAsync(new());
        Assert.All(requests, request => Assert.Equal(10, request.Top));
        Assert.Equal(10, requests.Last().Skip);
        Assert.Equal(10, cut.FindAll("tbody tr").Count);
        Assert.Equal(columns, cut.FindAll("tbody tr:first-child td").Count);
        Assert.Equal("10", cut.Find("tbody td").TextContent.Trim());
    }

    [Fact]
    public async Task RefreshAsync_SupersededRecovery_IgnoresLatePage()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = new TaskCompletionSource<GridLoadResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var phase = 0;
        CancellationToken recovery = default;

        ValueTask<GridLoadResult<int>> Load(GridState<int> state, CancellationToken token)
        {
            if (phase == 1 && state.Skip == 0)
            {
                recovery = token;
                started.TrySetResult();
                return new(pending.Task);
            }
            if (phase == 1) return ValueTask.FromResult(new GridLoadResult<int>([], 1));
            return ValueTask.FromResult(new GridLoadResult<int>([phase == 2 ? 99 : state.Skip + 1], 2));
        }

        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.DataProvider, Load)
            .Add(c => c.PageSize, 1));
        await cut.FindAll(".omni-grid-pager button").Last().ClickAsync(new());
        phase = 1;
        var refresh = cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        phase = 2;
        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        pending.SetResult(new GridLoadResult<int>([1], 1));
        await refresh;
        Assert.True(recovery.IsCancellationRequested);
        Assert.Equal("99", cut.Find("tbody td").TextContent.Trim());
        Assert.Contains("2 / 2", cut.Find(".omni-grid-pager").TextContent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefreshAsync_LastPageRemoved_RefetchesLastAvailablePage(bool shrinksAgain)
    {
        var total = 21;
        var offsets = new List<int>();
        ValueTask<GridLoadResult<int>> Load(GridState<int> state, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (shrinksAgain && total == 20 && state.Skip == 10) total = 4;
            offsets.Add(state.Skip);
            return ValueTask.FromResult(new GridLoadResult<int>(
                Enumerable.Range(1, total).Skip(state.Skip).Take(state.Top).ToArray(), total));
        }

        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Columns, Columns(1))
            .Add(c => c.DataProvider, Load)
            .Add(c => c.PageSize, 10));
        for (var page = 0; page < 2; page++)
            await cut.FindAll(".omni-grid-pager button").Last().ClickAsync(new());
        Assert.Equal("21", cut.Find("tbody td").TextContent.Trim());

        offsets.Clear();
        total = 20;
        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        if (shrinksAgain)
        {
            Assert.Equal([20, 10, 0], offsets);
            Assert.Equal("1", cut.Find("tbody td").TextContent.Trim());
            Assert.Empty(cut.FindAll(".omni-grid-pager"));
            return;
        }
        Assert.Equal([20, 10], offsets);
        Assert.Equal("11", cut.Find("tbody td").TextContent.Trim());
        Assert.Contains("2 / 2", cut.Find(".omni-grid-pager").TextContent);
        Assert.All(cut.FindAll(".omni-grid-pager button"), button =>
            Assert.False(string.IsNullOrWhiteSpace(button.GetAttribute("aria-label"))));
    }
}
