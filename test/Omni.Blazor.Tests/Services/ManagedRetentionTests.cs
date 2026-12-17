using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Omni.Blazor.Services;

namespace Omni.Blazor.Tests.Services;

public sealed class ManagedRetentionTests
{
    [Fact]
    public async Task DisposeAsync_ControladorAtivo_LiberaFilaPopoverEReferenciaJs()
    {
        await using var controller = new TransferQueueController();
        var references = new List<WeakReference>();
        for (var i = 0; i < 10; i++)
            await RenderAndReleaseAsync(controller, references);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.All(references, reference => Assert.False(reference.IsAlive));
        GC.KeepAlive(controller);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task RenderAndReleaseAsync(TransferQueueController controller, List<WeakReference> references)
    {
        await using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddSingleton<IOmniOverlayJsModule>(new TestJsModule(context.JSInterop.JSRuntime));
        var queue = context.Render<OmniTransferQueue>(p => p.Add(c => c.Controller, controller));
        var popover = context.Render<OmniPopover>(p => p.Add(c => c.Open, true)
            .Add(c => c.Trigger, builder => builder.AddContent(0, "Menu")));
        var call = context.JSInterop.Invocations.Single(i => i.Identifier == "omniBlazor.registerEsc");
        var receiver = Assert.IsType<DotNetObjectReference<OmniPopover>>(call.Arguments[1]);
        Assert.Same(popover.Instance, receiver.Value);
        references.Add(new(queue.Instance));
        references.Add(new(popover.Instance));
        references.Add(new(receiver));
        await context.DisposeComponentsAsync();
        Assert.Throws<ObjectDisposedException>(() => receiver.Value);
        context.JSInterop.VerifyInvoke("omniBlazor.unregisterEsc", 1);
    }
}
