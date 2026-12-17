namespace Omni.Blazor.Services;

/// <summary>Owns an element listener even when the component closes during JS registration.</summary>
internal sealed class KeyListenerRegistration : IAsyncDisposable
{
    private readonly object _sync = new();
    private IAsyncDisposable? _handle;
    private bool _disposed;

    internal async Task AttachAsync(Task<IAsyncDisposable> registration)
    {
        var handle = await registration;
        lock (_sync)
        {
            if (!_disposed)
            {
                _handle = handle;
                return;
            }
        }
        await handle.DisposeAsync();
    }

    public ValueTask DisposeAsync()
    {
        IAsyncDisposable? handle;
        lock (_sync)
        {
            _disposed = true;
            handle = _handle;
            _handle = null;
        }
        return handle?.DisposeAsync() ?? ValueTask.CompletedTask;
    }
}
