using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class ProviderTimeoutTests : TestContextBase
{
    private readonly TaskCanceledException _timeout = new("timeout", new TimeoutException());
    private readonly List<Exception> _errors = [];
    private int _calls;

    private ValueTask<OmniItemsPage<string>> SearchAsync(OmniItemsRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ++_calls == 1
            ? ValueTask.FromException<OmniItemsPage<string>>(_timeout)
            : ValueTask.FromResult(new OmniItemsPage<string>(["recovered"], 1));
    }

    [Fact]
    public async Task RefreshAsync_ActiveGridRequestTimesOut_ReportsOnceAndAllowsRetry()
    {
        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.DataLoadFailed, _errors.Add)
            .Add(c => c.DataProvider, (_, token) =>
            {
                token.ThrowIfCancellationRequested();
                return ++_calls == 2
                    ? ValueTask.FromException<GridLoadResult<int>>(_timeout)
                    : ValueTask.FromResult(new GridLoadResult<int>([42], 1));
            }));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cut.InvokeAsync(cut.Instance.RefreshAsync));
        Assert.Same(_timeout, Assert.Single(_errors));
        Assert.Equal("false", cut.Find(".omni-grid").GetAttribute("aria-busy"));
        await cut.Find(".omni-grid-feedback button").ClickAsync(new());
        Assert.Empty(cut.FindAll(".omni-grid-feedback"));
        Assert.Equal(3, _calls);
    }

    [Fact]
    public async Task LoadAsync_ActiveAutoCompleteRequestTimesOut_ReportsOnceAndAllowsRetry()
    {
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, SearchAsync)
            .Add(c => c.ItemsProviderFailed, _errors.Add)
            .Add(c => c.TextSelector, value => value ?? string.Empty));

        await cut.Find("input").FocusAsync(new());
        Assert.Same(_timeout, Assert.Single(_errors));
        await cut.Find("[role=alert] button").ClickAsync(new());
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Contains("recovered", cut.Markup);
        Assert.Equal(2, _calls);
    }

    [Fact]
    public async Task LoadAsync_ActiveSelectRequestTimesOut_ReportsOnceAndAllowsRetry()
    {
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, SearchAsync)
            .Add(c => c.ItemsProviderFailed, _errors.Add)
            .Add(c => c.TextSelector, value => value ?? string.Empty));

        await cut.Find(".omni-select-trigger").ClickAsync(new());
        Assert.Same(_timeout, Assert.Single(_errors));
        await cut.Find("[role=alert] button").ClickAsync(new());
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Contains("recovered", cut.Markup);
        Assert.Equal(2, _calls);
    }

    [Fact]
    public async Task LoadAsync_ActiveMultiSelectRequestTimesOut_ReportsOnceAndAllowsRetry()
    {
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.ItemsProvider, SearchAsync)
            .Add(c => c.ItemsProviderFailed, _errors.Add)
            .Add(c => c.TextSelector, value => value ?? string.Empty));

        await cut.Find(".omni-multiselect-trigger").ClickAsync(new());
        Assert.Same(_timeout, Assert.Single(_errors));
        await cut.Find("[role=alert] button").ClickAsync(new());
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Contains("recovered", cut.Markup);
        Assert.Equal(2, _calls);
    }
}
