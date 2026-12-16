using Microsoft.Extensions.DependencyInjection;

namespace Omni.Blazor.Tests.Components.Display;

public class DisplayLifetimeTests : TestContextBase
{
    [Fact]
    public async Task DisposeAsync_CarouselDisconnected_ReleasesHandleWithoutThrowing()
    {
        var runtime = new PendingDisplayRuntime("carouselCreate");
        Services.AddSingleton<IOmniDisplayJsModule>(new TestJsModule(runtime));
        var handle = new TrackedJsHandle { Disconnected = true };
        runtime.Pending.SetResult(handle);
        var cut = Render<OmniCarousel>(p => p.Add(c => c.Auto, false));

        await cut.Instance.DisposeAsync();

        Assert.Equal(["dispose", "DisposeAsync"], handle.Calls);
    }

    [Theory]
    [InlineData("carouselCreate")]
    [InlineData("parallax.create")]
    public async Task DisposeAsync_JavaScriptHandleArrivesLate_ReleasesBothResources(string method)
    {
        var runtime = new PendingDisplayRuntime(method);
        Services.AddSingleton<IOmniDisplayJsModule>(new TestJsModule(runtime));
        IAsyncDisposable component = method == "carouselCreate"
            ? Render<OmniCarousel>(p => p.Add(c => c.Auto, false)).Instance
            : Render<OmniParallax>().Instance;
        var reference = new TrackedJsHandle();
        await component.DisposeAsync();
        Assert.Equal(1, runtime.Requests);
        runtime.Pending.SetResult(reference);
        await reference.Released.WaitAsync(TimeSpan.FromSeconds(3), Xunit.TestContext.Current.CancellationToken);
        await component.DisposeAsync();
        Assert.Equal(["dispose", "DisposeAsync"], reference.Calls);
        Assert.Equal(0, Services.GetRequiredService<BreakpointService>().SubscriberCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DisposeAsync_LateScrollOrAdvance_DoesNotEmitSelection(bool scroll)
    {
        var changes = 0;
        var cut = Render<OmniCarousel>(p => p.Add(c => c.Auto, false)
            .Add(c => c.SelectedIndexChanged, _ => changes++)
            .AddChildContent<OmniCarouselItem>()
            .AddChildContent<OmniCarouselItem>());
        await cut.Instance.DisposeAsync();
        await cut.InvokeAsync(() => scroll ? cut.Instance.OnScroll(1) : cut.Instance.NextAsync());
        Assert.Equal(0, changes);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NavigateAsync_DisposedDuringSelection_SkipsChange(bool scroll)
    {
        OmniCarousel? carousel = null;
        var changes = 0;
        var cut = Render<OmniCarousel>(p => p.Add(c => c.Auto, false)
            .Add(c => c.SelectedIndexChanged, _ => carousel!.DisposeAsync().AsTask())
            .Add(c => c.Change, _ => changes++)
            .AddChildContent<OmniCarouselItem>()
            .AddChildContent<OmniCarouselItem>());
        carousel = cut.Instance;
        await cut.InvokeAsync(() => scroll ? carousel.OnScroll(1) : carousel.NextAsync());
        Assert.Equal(0, changes);
    }
}
