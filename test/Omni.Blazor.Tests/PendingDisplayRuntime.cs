using Microsoft.JSInterop;

namespace Omni.Blazor.Tests;

internal sealed class PendingDisplayRuntime(string method) : IJSRuntime
{
    public TaskCompletionSource<IJSObjectReference> Pending { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Requests { get; private set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier != "omniBlazor." + method) return default!;
        Requests++;
        return (TValue)await Pending.Task.WaitAsync(cancellationToken);
    }
}
