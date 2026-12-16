using Bunit;

namespace Omni.Blazor.Tests.Components.Data;

// The standard pending bUnit invocation expires on DefaultWaitTimeout, independently
// of the renderer. Only the test should decide when this write leaves the grid's queue.
internal sealed class PendingGridSaveHandler() : JSRuntimeInvocationHandlerBase<bool>(
    call => call.Identifier == "omniBlazor.storageSet" && Equals(call.Arguments[0], "omni.grid.sample"),
    isCatchAllHandler: false)
{
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal Task Started => _started.Task;

    internal void Complete(bool saved) => _completion.TrySetResult(saved);

    protected override Task<bool> HandleAsync(JSRuntimeInvocation invocation)
    {
        _started.TrySetResult();
        return _completion.Task;
    }
}
