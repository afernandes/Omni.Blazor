using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Omni.Blazor.Tests.Components.Layout;

public class ViewportLifetimeTests : TestContextBase
{
    private const string Subscribe = "omniBlazor.subscribeViewport";
    private const string Unsubscribe = "omniBlazor.unsubscribeViewport";

    [Fact]
    public async Task DisposeAsync_DisconnectedCircuit_ReleasesReceiverOnce()
    {
        JSInterop.Setup<string>(Subscribe, _ => true).SetResult("md");
        JSInterop.SetupVoid(Unsubscribe, _ => true).SetException(new JSDisconnectedException("Disconnected"));
        var service = Services.GetRequiredService<BreakpointService>();
        var subscription = await service.SubscribeAsync(_ => { });
        var reference = Assert.IsType<DotNetObjectReference<ViewportListener>>(
            JSInterop.VerifyInvoke(Subscribe).Arguments[1]);

        await subscription.DisposeAsync();
        await subscription.DisposeAsync();

        JSInterop.VerifyInvoke(Unsubscribe);
        Assert.Throws<ObjectDisposedException>(() => reference.Value);
    }

    [Fact]
    public async Task DisposeAsync_ListenerDisconnecting_IgnoresResizeUntilReferenceIsReleased()
    {
        JSInterop.Setup<string>(Subscribe, _ => true).SetResult("md");
        var pending = JSInterop.SetupVoid(Unsubscribe, _ => true);
        var service = Services.GetRequiredService<BreakpointService>();
        var handle = await service.SubscribeAsync(_ => { });
        var reference = Assert.IsType<DotNetObjectReference<ViewportListener>>(
            JSInterop.VerifyInvoke(Subscribe).Arguments[1]);
        var release = handle.DisposeAsync();
        try
        {
            await reference.Value.ChangedAsync("xl");
            Assert.Equal(Breakpoint.Md, service.Current);
        }
        finally
        {
            pending.SetVoidResult();
            await release;
        }
        Assert.Throws<ObjectDisposedException>(() => reference.Value);
    }

    [Fact]
    public async Task SubscribeAsync_ResizeDuringSharedRegistration_KeepsNewerValueOnce()
    {
        var pending = JSInterop.Setup<string>(Subscribe, _ => true);
        var service = Services.GetRequiredService<BreakpointService>();
        var one = new List<Breakpoint>();
        var two = new List<Breakpoint>();
        var first = service.SubscribeAsync(one.Add);
        var second = service.SubscribeAsync(two.Add);
        JSInterop.VerifyInvoke(Subscribe);
        await service.OnBreakpointChanged("xs");
        pending.SetResult("xl");
        await using var firstHandle = await first;
        await using var secondHandle = await second;
        Assert.Equal([Breakpoint.Xs], one);
        Assert.Equal([Breakpoint.Xs], two);
        Assert.Equal(Breakpoint.Xs, service.Current);
    }

    [Theory]
    [InlineData(nameof(OmniBreakpointProvider))]
    [InlineData(nameof(OmniHidden))]
    [InlineData(nameof(OmniDrawer))]
    [InlineData(nameof(OmniSplitView))]
    [InlineData(nameof(OmniParallax))]
    public async Task DisposeAsync_ViewportRegistrationPending_DetachesSubscriberImmediately(string name)
    {
        var pending = JSInterop.Setup<string>(Subscribe, _ => true);
        var service = Services.GetRequiredService<BreakpointService>();
        IAsyncDisposable component = name switch
        {
            nameof(OmniBreakpointProvider) => Render<OmniBreakpointProvider>().Instance,
            nameof(OmniHidden) => Render<OmniHidden>().Instance,
            nameof(OmniDrawer) => Render<OmniDrawer>(p => p.Add(c => c.Variant, DrawerVariant.Responsive)).Instance,
            nameof(OmniSplitView) => Render<OmniSplitView>().Instance,
            nameof(OmniParallax) => Render<OmniParallax>().Instance,
            _ => throw new ArgumentException(nameof(name))
        };
        Assert.Equal(1, service.SubscriberCount);
        await component.DisposeAsync();
        var remaining = service.SubscriberCount;
        pending.SetResult("xs");
        Assert.Equal(0, remaining);
        Assert.Equal(Breakpoint.Md, service.Current);
    }

    [Fact]
    public async Task SubscribeAsync_DisposedDuringRegistration_ReleasesListenerWithoutInitialCallback()
    {
        var service = Services.GetRequiredService<BreakpointService>();
        var pending = JSInterop.Setup<string>(Subscribe, _ => true);
        var calls = 0;
        var registration = service.SubscribeAsync(_ => calls++);
        await service.DisposeAsync();
        pending.SetResult("xs");
        await using var handle = await registration;
        Assert.Equal(0, calls);
        Assert.Equal(Breakpoint.Md, service.Current);
        Assert.Equal(JSInterop.VerifyInvoke(Subscribe).Arguments[0], JSInterop.VerifyInvoke(Unsubscribe).Arguments[0]);
    }

    [Fact]
    public async Task OnBreakpointChanged_FirstCallbackRemovesSecond_SkipsRemovedSubscriber()
    {
        var service = Services.GetRequiredService<BreakpointService>();
        IAsyncDisposable? second = null;
        await using var first = await service.SubscribeAsync(async _ =>
        {
            if (second is not null) await second.DisposeAsync();
        });
        var calls = 0;
        second = await service.SubscribeAsync(_ => calls++);
        await service.OnBreakpointChanged("xs");
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task OnBreakpointChanged_NestedResize_DoesNotReplayObsoleteValue()
    {
        var service = Services.GetRequiredService<BreakpointService>();
        await using var first = await service.SubscribeAsync(async bp =>
        {
            if (bp == Breakpoint.Xs) await service.OnBreakpointChanged("xl");
        });
        var seen = new List<Breakpoint>();
        await using var second = await service.SubscribeAsync(seen.Add);
        await service.OnBreakpointChanged("xs");
        Assert.Equal([Breakpoint.Md, Breakpoint.Xl], seen);
    }

    [Fact]
    public async Task DisposeAsync_LastUnsubscribePending_DoesNotDetachReplacement()
    {
        var service = Services.GetRequiredService<BreakpointService>();
        JSInterop.Setup<string>(Subscribe, _ => true).SetResult("md");
        var first = await service.SubscribeAsync(_ => { });
        var pending = JSInterop.SetupVoid(Unsubscribe, _ => true);
        var release = first.DisposeAsync();
        var second = await service.SubscribeAsync(_ => { });
        pending.SetVoidResult();
        await release;
        await second.DisposeAsync();
        var calls = JSInterop.Invocations[Unsubscribe];
        Assert.Equal(2, calls.Count);
        Assert.NotEqual(calls[0].Arguments[0], calls[1].Arguments[0]);
    }

    [Fact]
    public async Task DisposeAsync_DisconnectedFlyout_ReleasesDrawerOnce()
    {
        JSInterop.SetupVoid("omniBlazor.registerPanelMenuFlyout", _ => true).SetVoidResult();
        JSInterop.SetupVoid("omniBlazor.unregisterPanelMenuFlyout", _ => true)
            .SetException(new JSDisconnectedException("offline"));
        var cut = Render<OmniDrawer>();
        await cut.Instance.DisposeAsync();
        await cut.Instance.DisposeAsync();
        JSInterop.VerifyInvoke("omniBlazor.unregisterPanelMenuFlyout");
    }

    [Fact]
    public async Task DisposeAsync_PendingFlyoutRegistration_UnregistersOnce()
    {
        var pending = JSInterop.SetupVoid("omniBlazor.registerPanelMenuFlyout", _ => true);
        var cut = Render<OmniDrawer>();
        await cut.Instance.DisposeAsync();
        pending.SetVoidResult();
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("omniBlazor.unregisterPanelMenuFlyout"));
        await cut.Instance.DisposeAsync();
        JSInterop.VerifyInvoke("omniBlazor.unregisterPanelMenuFlyout");
    }
}
