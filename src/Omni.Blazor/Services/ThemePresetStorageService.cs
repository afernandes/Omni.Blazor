using Microsoft.JSInterop;

namespace Omni.Blazor.Services;

/// <summary>Stores a small theme preset in the current browser and origin. Consumers validate JSON before applying it.</summary>
public sealed class ThemePresetStorageService
{
    private const string Key = "omni.theme.studio.v1";
    private readonly IOmniCoreJsModule _js;

    internal ThemePresetStorageService(IOmniCoreJsModule js) => _js = js;

    public async ValueTask<bool> SaveAsync(string json, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > 2048) return false;
        try
        {
            return await _js.InvokeAsync<bool>("storageSet", cancellationToken, Key, json);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or JSDisconnectedException)
        {
            return false;
        }
    }

    public async ValueTask<string?> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("storageGet", cancellationToken, Key);
            return json is { Length: <= 2048 } ? json : null;
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or JSDisconnectedException)
        {
            return null;
        }
    }

    public async ValueTask<bool> RemoveAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _js.InvokeAsync<bool>("storageRemove", cancellationToken, Key);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or JSDisconnectedException)
        {
            return false;
        }
    }
}
