using Microsoft.JSInterop;

namespace Omni.Blazor.Tests;

internal sealed class TrackedJsHandle : IJSObjectReference
{
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool Disconnected { get; init; }
    public List<string> Calls { get; } = [];
    public Task Released => _released.Task;

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        Calls.Add(identifier);
        if (Disconnected) throw new JSDisconnectedException("Circuit disconnected");
        return ValueTask.FromResult(default(TValue)!);
    }

    public ValueTask DisposeAsync()
    {
        Calls.Add(nameof(DisposeAsync));
        _released.TrySetResult();
        if (Disconnected) throw new JSDisconnectedException("Circuit disconnected");
        return ValueTask.CompletedTask;
    }
}
