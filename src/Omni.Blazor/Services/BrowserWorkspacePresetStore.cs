using Microsoft.JSInterop;

namespace Omni.Blazor.Services;

internal sealed class BrowserWorkspacePresetStore(IOmniCoreJsModule js) : IWorkspacePresetStore
{
    private static string Key(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return "omni.preferences.v1." + key;
    }

    public async ValueTask<bool> WriteAsync(string key, string? value, CancellationToken token = default)
    {
        if (value?.Length > 65536) return false;
        try
        {
            return value is null ? await js.InvokeAsync<bool>("storageRemove", token, Key(key))
                : await js.InvokeAsync<bool>("storageSet", token, Key(key), value);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException) { return false; }
    }

    public async ValueTask<string?> ReadAsync(string key, CancellationToken token = default)
    {
        try
        {
            var value = await js.InvokeAsync<string?>("storageGet", token, Key(key));
            return value is { Length: <= 65536 } ? value : null;
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException) { return null; }
    }
}
