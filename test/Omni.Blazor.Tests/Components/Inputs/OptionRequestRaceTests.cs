using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public class OptionRequestRaceTests : TestContextBase
{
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
}
