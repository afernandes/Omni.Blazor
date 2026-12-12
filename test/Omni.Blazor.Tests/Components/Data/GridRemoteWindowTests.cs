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
            builder.CloseComponent();
        }
    };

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
