namespace Omni.Blazor.Tests.Components.Display;

public class NotificationLifetimeTests : TestContextBase
{
    [Fact]
    public async Task ReloadAsync_PreviousProviderDisposesDuringCancellation_SkipsReplacement()
    {
        var pending = new TaskCompletionSource<OmniItemsPage<NotificationItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
        OmniNotificationCenter? center = null;
        var calls = 0;
        var cut = Render<OmniNotificationCenter>(p => p.Add(c => c.ItemsProvider, async (_, token) =>
        {
            if (++calls != 2) return new([], 0);
            using var registration = token.Register(center!.Dispose);
            return await pending.Task;
        }));
        center = cut.Instance;
        var load = cut.InvokeAsync(() => center.ReloadAsync());
        cut.WaitForAssertion(() => Assert.Equal(2, calls));
        await cut.InvokeAsync(() => center.ReloadAsync());
        pending.SetResult(new([], 0));
        await load;
        Assert.Equal(2, calls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReloadAsync_CancellationCallbackThrows_ReleasesRequestAndAllowsCleanup(bool dispose)
    {
        var pending = new TaskCompletionSource<OmniItemsPage<NotificationItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniNotificationCenter>(p => p.Add(c => c.ItemsProvider, async (_, token) =>
        {
            if (++calls != 2) return new([], 0);
            using var registration = token.Register(() => throw new InvalidOperationException("Provider cancellation failed"));
            return await pending.Task;
        }));
        var load = cut.InvokeAsync(() => cut.Instance.ReloadAsync());
        cut.WaitForAssertion(() => Assert.Equal(2, calls));
        try
        {
            if (dispose) await cut.InvokeAsync(cut.Instance.Dispose);
            else await cut.InvokeAsync(() => cut.Instance.ReloadAsync());
        }
        finally
        {
            pending.SetResult(new([], 0));
            await load;
        }
        if (!dispose) await cut.InvokeAsync(() => cut.Instance.ReloadAsync());
        cut.Instance.Dispose();
        Assert.Equal(dispose ? 2 : 4, calls);
    }

    [Fact]
    public async Task ReloadAsync_PreCanceledToken_SkipsProvider()
    {
        var calls = 0;
        var cut = Render<OmniNotificationCenter>(p => p.Add(c => c.ItemsProvider, (_, _) =>
        {
            calls++;
            return ValueTask.FromResult(new OmniItemsPage<NotificationItem>([], 0));
        }));
        await cut.InvokeAsync(() => cut.Instance.ReloadAsync(new CancellationToken(true)));
        Assert.Equal(1, calls);
    }
}
