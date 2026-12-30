using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public class OptionRequestRaceTests : TestContextBase
{
    [Fact]
    public async Task LoadAsync_OffsetOverflow_RejectsInvalidRange()
    {
        using var coordinator = new ItemsProviderCoordinator<string>();
        await Assert.ThrowsAsync<OverflowException>(() => coordinator.LoadAsync(
            (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["last"], int.MaxValue)),
            new OmniItemsRequest(null, int.MaxValue, 1), TimeSpan.Zero, Xunit.TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("select")]
    [InlineData("multi")]
    [InlineData("autocomplete")]
    public async Task LoadMoreAsync_EmptyPageWithStaleTotal_StopsAtLastAvailableOption(string mode)
    {
        var offsets = new List<int>();
        ValueTask<OmniItemsPage<string>> Provider(OmniItemsRequest request, CancellationToken token)
        {
            offsets.Add(request.Skip);
            return ValueTask.FromResult(new OmniItemsPage<string>(request.Skip == 0 ? ["alpha"] : [], 10));
        }

        if (mode == "select")
        {
            var view = Render<OmniSelect<string>>(p => p.Add(c => c.ItemsProvider, Provider));
            await view.Find(".omni-select-trigger").ClickAsync(new());
            await VerifyAsync(view, ".omni-select-load-more");
        }
        else if (mode == "multi")
        {
            var view = Render<OmniMultiSelect<string>>(p => p.Add(c => c.ItemsProvider, Provider));
            await view.Find(".omni-multiselect-trigger").ClickAsync(new());
            await VerifyAsync(view, ".omni-select-load-more");
        }
        else
        {
            var view = Render<OmniAutoComplete<string>>(p => p.Add(c => c.ItemsProvider, Provider)
                .Add(c => c.DebounceMs, 0));
            await view.Find("input").InputAsync("a");
            await VerifyAsync(view, ".omni-autocomplete-load-more");
        }

        async Task VerifyAsync<T>(IRenderedComponent<T> view, string selector) where T : IComponent
        {
            await view.Find(selector).ClickAsync(new());
            Assert.Equal([0, 1], offsets);
            Assert.Contains("alpha", view.Find("[role=option]").TextContent);
            Assert.Empty(view.FindAll(selector));
        }
    }

    [Fact]
    public async Task LoadMoreAsync_ProviderReplacedDuringSecondPage_IgnoresOldPage()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken previous = default;
        var view = Render<OmniSelect<string>>(p => p.Add(c => c.ItemsProvider, (request, token) =>
        {
            if (request.Skip == 0) return ValueTask.FromResult(new OmniItemsPage<string>(["first"], 2));
            previous = token;
            return new(pending.Task);
        }));
        await view.Find(".omni-select-trigger").ClickAsync(new());
        var load = view.Find(".omni-select-load-more").ClickAsync(new());
        view.WaitForAssertion(() => Assert.True(previous.CanBeCanceled));
        view.Render(p => p.Add(c => c.ItemsProvider, (_, _) =>
            ValueTask.FromResult(new OmniItemsPage<string>(["replacement"], 1))));
        pending.SetResult(new(["obsolete"], 2));
        await load;

        Assert.True(previous.IsCancellationRequested);
        Assert.Equal("replacement", Assert.Single(view.FindAll("[role=option]")).TextContent.Trim());
        Assert.Empty(view.FindAll(".omni-select-load-more"));
    }

    [Fact]
    public async Task OpenAsync_NewSearchDuringRegistration_DoesNotRestartLatestQuery()
    {
        var pending = JSInterop.SetupVoid("omniBlazor.registerClickOutside", _ => true);
        var calls = new List<string?>();
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.ItemsProvider, (request, _) =>
            {
                calls.Add(request.Search);
                return ValueTask.FromResult(new OmniItemsPage<string>([request.Search!], 1));
            }));
        var opening = cut.Find("input").InputAsync("a");
        try
        {
            cut.WaitForAssertion(() => Assert.Single(pending.Invocations));
            await cut.Find("input").InputAsync("ab");
        }
        finally
        {
            pending.SetVoidResult();
            await opening;
        }

        Assert.Equal(["ab"], calls);
        Assert.Equal("ab", cut.Find("[role=option]").TextContent.Trim());
    }

    [Fact]
    public async Task OpenAsync_SourceChangedDuringRegistration_QueriesNewProviderOnlyOnce()
    {
        var pending = JSInterop.SetupVoid("omniBlazor.registerClickOutside", _ => true);
        var calls = 0;
        var cut = Render<OmniSelect<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["old"], 1))));
        var opening = cut.Find(".omni-select-trigger").ClickAsync(new());
        try
        {
            cut.WaitForAssertion(() => Assert.Single(pending.Invocations));
            cut.Render(p => p.Add(c => c.ItemsProvider, (_, _) =>
            {
                calls++;
                return ValueTask.FromResult(new OmniItemsPage<string>(["new"], 1));
            }));
        }
        finally
        {
            pending.SetVoidResult();
            await opening;
        }

        Assert.Equal(1, calls);
        Assert.Equal("new", cut.Find("[role=option]").TextContent.Trim());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OpenAsync_ReopenedBeforeRegistrationCompletes_OnlyLatestOpeningLoads(bool editable)
    {
        var pending = JSInterop.SetupVoid("omniBlazor.registerClickOutside", _ => true);
        var calls = 0;
        ValueTask<OmniItemsPage<string>> Provider(OmniItemsRequest request, CancellationToken token)
        {
            calls++;
            return ValueTask.FromResult(new OmniItemsPage<string>(["item"], 1));
        }

        var trigger = editable
            ? Render<OmniAutoComplete<string>>(p => p
                .Add(c => c.DebounceMs, 0)
                .Add(c => c.ItemsProvider, Provider)).Find("input")
            : Render<OmniSelect<string>>(p => p.Add(c => c.ItemsProvider, Provider)).Find(".omni-select-trigger");
        var first = trigger.KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "ArrowDown" });
        Task second = Task.CompletedTask;
        try
        {
            Assert.Single(pending.Invocations);
            trigger.KeyDown("Escape");
            second = trigger.KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "ArrowDown" });
            Assert.Equal(2, pending.Invocations.Count);
            Assert.NotEqual(pending.Invocations.First().Arguments[0], pending.Invocations.Last().Arguments[0]);
        }
        finally
        {
            pending.SetVoidResult();
            await Task.WhenAll(first, second);
        }

        Assert.Equal(1, calls);
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        trigger.KeyDown("Escape");
        Assert.Equal(2, JSInterop.Invocations.Count(call => call.Identifier == "omniBlazor.unregisterClickOutside"));
    }

    [Fact]
    public async Task OnSearchChangedAsync_LateFailure_DoesNotReplaceMultiSelectResults()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var failures = new List<Exception>();
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Searchable, true)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.ItemsProviderFailed, failures.Add)
            .Add(c => c.ItemsProvider, (request, token) =>
            {
                if (request.Search != "old")
                    return ValueTask.FromResult(new OmniItemsPage<string>([request.Search ?? "initial"], 1));
                started.SetResult(token);
                return new(pending.Task);
            }));
        cut.Find(".omni-multiselect-trigger").Click();
        var previous = cut.Find(".omni-multiselect-search input").InputAsync("old");
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.Find(".omni-multiselect-search input").InputAsync("new");
        pending.SetException(new InvalidOperationException("stale"));
        await previous;

        Assert.True(token.IsCancellationRequested);
        Assert.Empty(failures);
        Assert.Contains("new", cut.Find("[role=option]").TextContent);
    }

    [Fact]
    public async Task LoadAsync_AlreadyCanceled_DoesNotCallProviderOrCancelActiveRequest()
    {
        using var coordinator = new ItemsProviderCoordinator<string>();
        using var canceled = new CancellationTokenSource();
        canceled.Cancel();
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var request = new OmniItemsRequest("query", 0, 10);
        var active = coordinator.LoadAsync((_, _) => new(pending.Task), request, TimeSpan.Zero,
            Xunit.TestContext.Current.CancellationToken);
        var calls = 0;
        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => coordinator.LoadAsync((_, _) =>
            {
                calls++;
                return ValueTask.FromResult(new OmniItemsPage<string>(["ignored"], 1));
            }, request, TimeSpan.Zero, canceled.Token));
        }
        finally
        {
            pending.SetResult(new(["active"], 1));
        }

        var result = await active;
        Assert.Equal(0, calls);
        Assert.Equal("active", Assert.Single(result!.Items));
    }

    [Fact]
    public async Task ArrowDown_PendingAutoCompleteRegistrationSL54_KeepsFirstOptionActive()
    {
        var pending = JSInterop.SetupVoid("omniBlazor.registerClickOutside", _ => true);
        var cut = Render<OmniAutoComplete<string>>(p => p.Add(c => c.Items, new[] { "A", "B" }));
        var input = cut.Find("input");
        var opening = input.FocusAsync(new());
        try
        {
            cut.WaitForAssertion(() => Assert.Single(pending.Invocations));
            input.KeyDown("ArrowDown");
        }
        finally
        {
            pending.SetVoidResult();
        }
        await opening;
        var first = cut.FindAll("[role=option]")[0];
        Assert.Contains("omni-active", first.ClassList);
        Assert.Equal(first.Id, input.GetAttribute("aria-activedescendant"));
        input.KeyDown("Enter");
        Assert.Equal("A", cut.Instance.Value);
    }
}
