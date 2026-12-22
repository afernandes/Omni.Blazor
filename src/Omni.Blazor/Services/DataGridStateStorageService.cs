using System.Text.Json;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.Serialization;

namespace Omni.Blazor.Services;

/// <summary>Typed, trimming-safe local-storage boundary for DataGrid view preferences.</summary>
public sealed class DataGridStateStorageService
{
    private const string Prefix = "omni.grid.";
    private readonly IOmniCoreJsModule _js;

    internal DataGridStateStorageService(IOmniCoreJsModule js) => _js = js;

    /// <summary>Loads a persisted state, returning null for unavailable or malformed browser storage.</summary>
    public async ValueTask<DataGridViewState?> LoadAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            string? json = await _js.InvokeAsync<string?>(
                "storageGet",
                cancellationToken,
                Prefix + key);
            DataGridViewState? state = string.IsNullOrWhiteSpace(json)
                ? null
                : JsonSerializer.Deserialize(json, OmniJsonSerializerContext.Default.DataGridViewState);
            return state?.Version == DataGridViewState.CurrentVersion ? state : null;
        }
        catch (Exception exception) when (IsUnavailableStorage(exception))
        {
            return null;
        }
    }

    /// <summary>Saves a state. Browser storage failures are treated as unavailable persistence.</summary>
    public async ValueTask<bool> SaveAsync(
        string key,
        DataGridViewState state,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(state);
        try
        {
            string json = JsonSerializer.Serialize(state, OmniJsonSerializerContext.Default.DataGridViewState);
            return await _js.InvokeAsync<bool>("storageSet", cancellationToken, Prefix + key, json);
        }
        catch (Exception exception) when (IsUnavailableStorage(exception))
        {
            return false;
        }
    }

    /// <summary>Removes a persisted state.</summary>
    public async ValueTask<bool> RemoveAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            return await _js.InvokeAsync<bool>("storageRemove", cancellationToken, Prefix + key);
        }
        catch (Exception exception) when (IsUnavailableStorage(exception))
        {
            return false;
        }
    }

    private static bool IsUnavailableStorage(Exception exception)
        => exception is JSException
            or JSDisconnectedException
            or InvalidOperationException
            or ObjectDisposedException
            or JsonException;

    internal async ValueTask<bool> SavePivotAsync(string key, PivotConfiguration layout)
    {
        try
        {
            var json = JsonSerializer.Serialize(layout, OmniJsonSerializerContext.Default.PivotConfiguration);
            return await _js.InvokeAsync<bool>("storageSet", CancellationToken.None, "omni.pivot." + key, json);
        }
        catch (Exception exception) when (IsUnavailableStorage(exception)) { return false; }
    }

    internal async ValueTask<PivotConfiguration?> LoadPivotAsync(string key)
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("storageGet", CancellationToken.None, "omni.pivot." + key);
            return json is null ? null : JsonSerializer.Deserialize(json, OmniJsonSerializerContext.Default.PivotConfiguration);
        }
        catch (Exception exception) when (IsUnavailableStorage(exception)) { return null; }
    }

    internal async ValueTask<TreeGridLayout?> LoadTreeColumnsAsync(string key)
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("storageGet", CancellationToken.None, "omni.tree." + key);
            return json is { Length: > 0 and <= 65536 }
                ? JsonSerializer.Deserialize(json, OmniJsonSerializerContext.Default.TreeGridLayout) : null;
        }
        catch (Exception exception) when (IsUnavailableStorage(exception)) { return null; }
    }

    internal async ValueTask<bool> SaveTreeColumnsAsync(string key, TreeGridLayout columns)
    {
        try
        {
            string json = JsonSerializer.Serialize(columns, OmniJsonSerializerContext.Default.TreeGridLayout);
            return json.Length <= 65536 && await _js.InvokeAsync<bool>("storageSet", CancellationToken.None,
                "omni.tree." + key, json);
        }
        catch (Exception exception) when (IsUnavailableStorage(exception)) { return false; }
    }

    internal async ValueTask<Dictionary<string, TreeGridLayout>?> LoadTreeViewsAsync(string key)
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("storageGet", CancellationToken.None, "omni.treeViews." + key);
            if (string.IsNullOrEmpty(json)) return [];
            return json.Length <= 65536 ? JsonSerializer.Deserialize(json, OmniJsonSerializerContext.Default.TreeViews) : null;
        }
        catch (Exception exception) when (IsUnavailableStorage(exception)) { return null; }
    }

    internal async ValueTask<bool> SaveTreeViewsAsync(string key, Dictionary<string, TreeGridLayout> views)
    {
        try
        {
            var json = JsonSerializer.Serialize(views, OmniJsonSerializerContext.Default.TreeViews);
            return json.Length <= 65536 && await _js.InvokeAsync<bool>("storageSet", CancellationToken.None,
                "omni.treeViews." + key, json);
        }
        catch (Exception exception) when (IsUnavailableStorage(exception)) { return false; }
    }
}
