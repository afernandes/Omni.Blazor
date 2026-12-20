using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Omni.Blazor.Tests.Services;

public sealed class OverlayLifecycleTests : TestContextBase
{
    [Fact]
    public async Task DisposeAsync_AtivacaoPendente_AguardaAntesDeDesmontar()
    {
        var pending = JSInterop.Setup<bool>("omniBlazor.setupOverlay", _ => true);
        var overlay = new OverlayLifecycle(Services.GetRequiredService<IOmniOverlayJsModule>(),
            Services.GetRequiredService<ScrollManager>(), "drawer");
        using var receiver = DotNetObjectReference.Create(this);
        var activation = overlay.ActivateAsync(receiver);
        var disposal = overlay.DisposeAsync().AsTask();
        try
        {
            Assert.False(disposal.IsCompleted);
            Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "omniBlazor.teardownOverlay");
        }
        finally
        {
            pending.SetResult(true);
            await Task.WhenAll(activation, disposal);
        }

        await overlay.ActivateAsync(receiver);
        JSInterop.VerifyInvoke("omniBlazor.setupOverlay", 1);
        JSInterop.VerifyInvoke("omniBlazor.teardownOverlay", 1);
        JSInterop.VerifyInvoke("omniBlazor.unlockScroll", 1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeactivateAsync_InteropCancelado_SomenteDescarteToleraCancelamento(bool disposing)
    {
        JSInterop.Setup<bool>("omniBlazor.teardownOverlay", _ => true).SetException(new TaskCanceledException());
        var overlay = new OverlayLifecycle(Services.GetRequiredService<IOmniOverlayJsModule>(),
            Services.GetRequiredService<ScrollManager>(), "dialog");
        using var receiver = DotNetObjectReference.Create(this);
        await overlay.ActivateAsync(receiver);

        if (!disposing)
            await Assert.ThrowsAnyAsync<OperationCanceledException>(overlay.DeactivateAsync);
        await overlay.DisposeAsync();
        await overlay.DisposeAsync();

        Assert.False(overlay.IsActive);
        JSInterop.VerifyInvoke("omniBlazor.teardownOverlay", 1);
        JSInterop.VerifyInvoke("omniBlazor.unlockScroll", 1);
    }

    [Fact]
    public async Task DisposeAsync_SemBloqueioDeRolagem_PreservaBloqueioExterno()
    {
        var overlay = new OverlayLifecycle(Services.GetRequiredService<IOmniOverlayJsModule>(),
            Services.GetRequiredService<ScrollManager>(), "sheet");
        using var receiver = DotNetObjectReference.Create(this);
        await overlay.ActivateAsync(receiver, lockScroll: false);
        await overlay.DisposeAsync();

        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "omniBlazor.unlockScroll");
    }
}
