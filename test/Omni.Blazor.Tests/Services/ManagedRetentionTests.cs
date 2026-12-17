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
        var runtime = new OverlayRegistrationRuntime();
        var references = new List<WeakReference>();
        for (var i = 0; i < 10; i++)
            await RenderAndReleaseAsync(controller, runtime, references);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.All(references, reference => Assert.False(reference.IsAlive));
        Assert.Equal(10, runtime.Removals);
        GC.KeepAlive(controller);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task RenderAndReleaseAsync(TransferQueueController controller,
        OverlayRegistrationRuntime runtime, List<WeakReference> references)
    {
        await using var context = new BunitContext();
        context.Services.AddSingleton<IOmniOverlayJsModule>(new TestJsModule(runtime));
        var queue = context.Render<OmniTransferQueue>(p => p.Add(c => c.Controller, controller));
        var popover = context.Render<OmniPopover>(p => p.Add(c => c.Open, true)
            .Add(c => c.Trigger, builder => builder.AddContent(0, "Menu")));
        var receiver = Assert.IsType<DotNetObjectReference<OmniPopover>>(runtime.Receiver);
        Assert.Same(popover.Instance, receiver.Value);
        references.Add(new(queue.Instance));
        references.Add(new(popover.Instance));
        references.Add(new(receiver));
        await context.DisposeComponentsAsync();
        Assert.Throws<ObjectDisposedException>(() => receiver.Value);
        Assert.Null(runtime.Receiver);
    }
}
