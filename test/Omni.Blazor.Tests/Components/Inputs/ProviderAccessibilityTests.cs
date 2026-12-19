using AngleSharp.Dom;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class ProviderAccessibilityTests : TestContextBase
{
    [Theory]
    [InlineData("autocomplete")]
    [InlineData("select")]
    [InlineData("multi")]
    public async Task LoadAsync_PendingFailureRetryEmpty_AnnouncesEachState(string control)
    {
        var response = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        OmniItemsProvider<string> provider = (_, _) =>
        {
            started.TrySetResult();
            return ++calls == 1 ? new(response.Task) : ValueTask.FromResult(new OmniItemsPage<string>([], 0));
        };

        var (find, trigger, opening, _) = Open(control, provider);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        Assert.Equal("true", find(trigger).GetAttribute("aria-busy"));
        Assert.False(string.IsNullOrWhiteSpace(find("[role=status]").TextContent));
        Assert.Null(find("[role=status]").Closest("[role=listbox]"));
        response.SetException(new InvalidOperationException("internal diagnostic"));
        await opening;
        Assert.Equal("false", find(trigger).GetAttribute("aria-busy"));
        Assert.DoesNotContain("internal diagnostic", find("[role=alert]").TextContent);
        Assert.Null(find("[role=alert]").Closest("[role=listbox]"));
        await find("[role=alert] button").ClickAsync(new());
        Assert.Equal(2, calls);
        Assert.Equal("false", find(trigger).GetAttribute("aria-busy"));
        Assert.False(string.IsNullOrWhiteSpace(find("[role=status]").TextContent));
    }

    [Theory]
    [InlineData("autocomplete")]
    [InlineData("select")]
    [InlineData("multi")]
    public async Task OnParametersSet_DisabledDuringRequest_ClosesAndIgnoresLateResponse(string control)
    {
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var (find, trigger, opening, disable) = Open(control, (_, token) =>
        {
            started.SetResult(token);
            return new(response.Task);
        });
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        disable();
        var cancelled = token.IsCancellationRequested;
        response.SetResult(new(["late"], 1));
        await opening;

        Assert.True(cancelled);
        var element = find(trigger);
        Assert.Equal("false", element.GetAttribute("aria-expanded"));
        Assert.True(element.HasAttribute("disabled") || element.GetAttribute("aria-disabled") == "true");
        Assert.Null(element.Owner!.QuerySelector("[role=option]"));
    }

    [Theory]
    [InlineData("autocomplete")]
    [InlineData("select")]
    public async Task KeyDown_AppendFailed_EnterRetriesInsteadOfSelectingHiddenOption(string control)
    {
        var requests = new List<int>();
        var (find, trigger, opening, _) = Open(control, (request, _) =>
        {
            requests.Add(request.Skip);
            if (requests.Count == 2) throw new IOException("transport");
            return ValueTask.FromResult(new OmniItemsPage<string>(["first"], 2));
        });
        await opening;
        find(trigger).KeyDown("End");
        find(trigger).KeyDown("ArrowDown");
        Assert.Equal([0, 1], requests);
        Assert.Null(find(trigger).GetAttribute("aria-activedescendant"));
        Assert.NotNull(find("[role=alert]"));
        find(trigger).KeyDown("Enter");
        Assert.Equal([0, 1, 0], requests);
        Assert.Equal("true", find(trigger).GetAttribute("aria-expanded"));
        Assert.Equal("first", find("[role=option]").TextContent.Trim());
    }

    private (Func<string, IElement> Find, string Trigger, Task Opening, Action Disable) Open(
        string control, OmniItemsProvider<string> provider)
    {
        Func<string, IElement> find;
        Action disable;
        string trigger;
        Task opening;
        if (control == "autocomplete")
        {
            var cut = Render<OmniAutoComplete<string>>(p => p.Add(c => c.ItemsProvider, provider).Add(c => c.DebounceMs, 0));
            disable = () => cut.Render(p => p.Add(c => c.Disabled, true));
            find = selector => cut.Find(selector);
            trigger = "input";
            opening = find(trigger).InputAsync("abc");
        }
        else if (control == "select")
        {
            var cut = Render<OmniSelect<string>>(p => p.Add(c => c.ItemsProvider, provider));
            disable = () => cut.Render(p => p.Add(c => c.Disabled, true));
            find = selector => cut.Find(selector);
            trigger = ".omni-select-trigger";
            opening = find(trigger).ClickAsync(new());
        }
        else
        {
            var cut = Render<OmniMultiSelect<string>>(p => p.Add(c => c.ItemsProvider, provider));
            disable = () => cut.Render(p => p.Add(c => c.Disabled, true));
            find = selector => cut.Find(selector);
            trigger = ".omni-multiselect-trigger";
            opening = find(trigger).ClickAsync(new());
        }

        return (find, trigger, opening, disable);
    }
}
