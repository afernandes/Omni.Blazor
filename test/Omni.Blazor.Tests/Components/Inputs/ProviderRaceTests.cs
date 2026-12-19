using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class ProviderRaceTests : TestContextBase
{
    [Theory]
    [InlineData("autocomplete", false)]
    [InlineData("autocomplete", true)]
    [InlineData("select", false)]
    [InlineData("select", true)]
    [InlineData("multi", false)]
    [InlineData("multi", true)]
    public async Task ItemsProvider_ObsoleteCompletion_OnlyPublishesCurrentOptions(string control, bool fail)
    {
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var errors = 0;
        OmniItemsProvider<string> old = (_, token) =>
        {
            started.TrySetResult(token);
            return new(pending.Task);
        };
        OmniItemsProvider<string> current = (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(["current"], 1));

        async Task CompleteAsync(Task request, Action replace)
        {
            var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
            replace();
            if (fail) pending.SetException(new InvalidOperationException("obsolete"));
            else pending.SetResult(new(["stale"], 1));
            await request.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
            Assert.True(token.IsCancellationRequested);
            Assert.Equal(0, errors);
        }

        if (control == "autocomplete")
        {
            var cut = Render<OmniAutoComplete<string>>(p => p.Add(c => c.ItemsProvider, old)
                .Add(c => c.DebounceMs, 0).Add(c => c.ItemsProviderFailed, _ => { errors++; }));
            await CompleteAsync(cut.Find("input").InputAsync("abc"), () => cut.Render(p => p.Add(c => c.ItemsProvider, current)));
            cut.WaitForAssertion(() => Assert.Equal("current", Assert.Single(cut.FindAll("[role=option]")).TextContent.Trim()));
        }
        else if (control == "select")
        {
            var cut = Render<OmniSelect<string>>(p => p.Add(c => c.ItemsProvider, old)
                .Add(c => c.ItemsProviderFailed, _ => { errors++; }));
            await CompleteAsync(cut.Find(".omni-select-trigger").ClickAsync(new()), () => cut.Render(p => p.Add(c => c.ItemsProvider, current)));
            cut.WaitForAssertion(() => Assert.Equal("current", Assert.Single(cut.FindAll("[role=option]")).TextContent.Trim()));
        }
        else
        {
            var cut = Render<OmniMultiSelect<string>>(p => p.Add(c => c.ItemsProvider, old)
                .Add(c => c.ItemsProviderFailed, _ => { errors++; }));
            await CompleteAsync(cut.Find(".omni-multiselect-trigger").ClickAsync(new()), () => cut.Render(p => p.Add(c => c.ItemsProvider, current)));
            cut.WaitForAssertion(() => Assert.Equal("current", Assert.Single(cut.FindAll("[role=option]")).TextContent.Trim()));
        }
    }
}
