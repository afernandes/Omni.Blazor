using Bunit;
using Microsoft.JSInterop;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Layout;

public class OmniMediaQueryTests : TestContextBase
{
    private const string Subscribe = "omniBlazor.subscribeMediaQuery";
    private const string Unsubscribe = "omniBlazor.unsubscribeMediaQuery";

    [Fact]
    public void Render_QueryCleared_UnsubscribesAndIgnoresOldEvents()
    {
        JSInterop.Setup<bool>(Subscribe, _ => true).SetResult(true);
        var changes = new List<bool>();
        var cut = Render<OmniMediaQuery>(p => p.Add(c => c.Query, "screen").Add(c => c.Change, changes.Add));
        cut.Render(p => p.Add(c => c.Query, (string?)null));
        Assert.Equal(JSInterop.VerifyInvoke(Subscribe).Arguments[0], JSInterop.VerifyInvoke(Unsubscribe).Arguments[0]);
        Assert.Equal([true, false], changes);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Render_PendingSubscription_ReleasesObsoleteListener(bool dispose)
    {
        var pending = JSInterop.Setup<bool>(Subscribe, call => Equals(call.Arguments[1], "screen"));
        JSInterop.Setup<bool>(Subscribe, call => Equals(call.Arguments[1], "print")).SetResult(false);
        var changes = new List<bool>();
        var cut = Render<OmniMediaQuery>(p => p.Add(c => c.Query, "screen").Add(c => c.Change, changes.Add));
        if (dispose) await cut.Instance.DisposeAsync();
        else cut.Render(p => p.Add(c => c.Query, "print"));
        pending.SetResult(true);
        cut.WaitForAssertion(() => Assert.Equal(JSInterop.Invocations[Subscribe][0].Arguments[0],
            JSInterop.VerifyInvoke(Unsubscribe).Arguments[0]));
        Assert.Empty(changes);
    }

    [Fact]
    public void Render_TransientFailure_RetriesOnNextRender()
    {
        JSInterop.Setup<bool>(Subscribe, _ => true).SetException(new JSDisconnectedException("offline"));
        var cut = Render<OmniMediaQuery>(p => p.Add(c => c.Query, "screen"));
        cut.Render(p => p.Add(c => c.Query, "screen"));
        JSInterop.VerifyInvoke(Subscribe, 2);
    }

    [Fact]
    public void Render_ConsumerThrows_PropagatesFailure()
    {
        JSInterop.Setup<bool>(Subscribe, _ => true).SetResult(true);
        Assert.Throws<InvalidOperationException>(() => Render<OmniMediaQuery>(p => p
            .Add(c => c.Query, "screen")
            .Add(c => c.Change, (Action<bool>)(_ => throw new InvalidOperationException("consumer")))));
    }

    [Fact]
    public async Task ChangedAsync_SupersededCallback_OnlyCurrentSubscriptionCanNotify()
    {
        JSInterop.Setup<bool>(Subscribe, _ => true).SetResult(false);
        var events = new List<bool>();
        var cut = Render<OmniMediaQuery>(p => p.Add(c => c.Query, "screen").Add(c => c.Change, events.Add));
        var old = ((DotNetObjectReference<MediaQuerySubscription>)JSInterop.Invocations[Subscribe][0].Arguments[2]!).Value;
        cut.Render(p => p.Add(c => c.Query, "print"));
        var current = ((DotNetObjectReference<MediaQuerySubscription>)JSInterop.Invocations[Subscribe][1].Arguments[2]!).Value;
        await cut.InvokeAsync(() => old.ChangedAsync(true));
        Assert.Empty(events);
        await cut.InvokeAsync(() => current.ChangedAsync(true));
        await cut.InvokeAsync(() => current.ChangedAsync(true));
        Assert.Equal([true], events);
        await cut.InvokeAsync(() => cut.Instance.DisposeAsync().AsTask());
        await cut.InvokeAsync(() => current.ChangedAsync(false));
        Assert.Equal([true], events);
        JSInterop.VerifyInvoke(Unsubscribe, 2);
    }

    [Theory]
    [InlineData(Breakpoint.Xs, 0)]
    [InlineData(Breakpoint.Sm, 576)]
    [InlineData(Breakpoint.Md, 768)]
    [InlineData(Breakpoint.Lg, 992)]
    [InlineData(Breakpoint.Xl, 1200)]
    [InlineData(Breakpoint.Xxl, 1400)]
    public async Task Render_Breakpoint_UpdatesRenderFragmentAndReleasesListener(Breakpoint breakpoint, int width)
    {
        JSInterop.Setup<bool>(Subscribe, _ => true).SetResult(false);
        var changes = new List<bool>();
        var cut = Render<OmniMediaQuery>(p => p
            .Add(c => c.Breakpoint, breakpoint)
            .Add(c => c.MatchesChanged, changes.Add)
            .Add(c => c.ChildContent, match => builder => builder.AddContent(0, match ? "yes" : "no")));
        Assert.Equal($"(min-width: {width}px)", JSInterop.VerifyInvoke(Subscribe).Arguments[1]);
        Assert.Equal("no", cut.Markup);
        await cut.InvokeAsync(() => cut.Instance.OnMediaQueryChanged(true));
        Assert.Equal("yes", cut.Markup);
        Assert.Equal([true], changes);
        await cut.Instance.DisposeAsync();
        JSInterop.VerifyInvoke(Unsubscribe);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DisposeAsync_ModuleUnavailable_ReleasesReferenceOnce(bool disconnected)
    {
        JSInterop.Setup<bool>(Subscribe, _ => true).SetResult(true);
        Exception failure = disconnected ? new JSDisconnectedException("offline") : new ObjectDisposedException("module");
        JSInterop.SetupVoid(Unsubscribe, _ => true).SetException(failure);
        var cut = Render<OmniMediaQuery>(p => p.Add(c => c.Query, "screen"));
        var reference = (DotNetObjectReference<MediaQuerySubscription>)JSInterop.VerifyInvoke(Subscribe).Arguments[2]!;
        await cut.Instance.DisposeAsync();
        await cut.Instance.DisposeAsync();
        JSInterop.VerifyInvoke(Unsubscribe);
        Assert.Throws<ObjectDisposedException>(() => reference.Value);
    }
}
