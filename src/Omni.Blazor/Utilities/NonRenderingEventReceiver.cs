using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Utilities;

/// <summary>Dispatches callbacks that explicitly request rendering only when state changes.</summary>
internal sealed class NonRenderingEventReceiver : IHandleEvent
{
    internal static NonRenderingEventReceiver Instance { get; } = new();

    private NonRenderingEventReceiver() { }

    Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem item, object? arg)
    {
        return item.InvokeAsync(arg);
    }
}
