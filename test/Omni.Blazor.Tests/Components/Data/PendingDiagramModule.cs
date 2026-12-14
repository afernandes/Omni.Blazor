using System.Diagnostics.CodeAnalysis;
using Microsoft.JSInterop;
using Omni.Blazor.Services;

namespace Omni.Blazor.Tests.Components.Data;

internal sealed class PendingDiagramModule : IOmniDiagramJsModule
{
    public string ModulePath => "omni-diagram.js";
    public object? Receiver { get; private set; }
    public TaskCompletionSource<IJSObjectReference> Pending { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ValueTask<IJSObjectReference> InitializeAsync<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] TReceiver>(
        string elementId,
        DotNetObjectReference<TReceiver> receiver,
        object options,
        CancellationToken cancellationToken = default)
        where TReceiver : class
    {
        Receiver = receiver;
        return new(Pending.Task.WaitAsync(cancellationToken));
    }

    public ValueTask DisposeAsync()
    {
        Pending.TrySetCanceled();
        return ValueTask.CompletedTask;
    }
}
