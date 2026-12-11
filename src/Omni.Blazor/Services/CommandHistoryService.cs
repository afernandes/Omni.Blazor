using System.Collections.ObjectModel;
using System.Text.Json;
using Microsoft.JSInterop;
using Omni.Blazor.Serialization;

namespace Omni.Blazor.Services;

/// <summary>Scoped command recency with immutable snapshots and bounded retention.
/// Keeps 128 namespaces with 100 labels each. Persistence is best-effort.</summary>
public sealed class CommandHistoryService
{
    private readonly IOmniCoreJsModule _js;
    private readonly object _sync = new();
    private readonly SemaphoreSlim _writeGate = new(1);
    private readonly Dictionary<string, CommandHistoryState> _states = new(StringComparer.Ordinal);
    private long _access;

    internal CommandHistoryService(IOmniCoreJsModule js) => _js = js;
    private static string StorageKey(string ns) => $"omni-cmdk-mru:{ns}";

    /// <summary>Loads an immutable snapshot; unavailable or invalid storage produces an empty map.</summary>
    public async Task<IReadOnlyDictionary<string, long>> LoadAsync(string ns)
    {
        ArgumentNullException.ThrowIfNull(ns);
        CommandHistoryState state;
        long version;
        lock (_sync)
        {
            state = GetState(ns);
            if (state.Loaded) return Snapshot(state);
            version = state.Version;
        }
        Dictionary<string, long>? parsed = null;
        try
        {
            string? json = await _js.InvokeAsync<string?>("storageGet", StorageKey(ns));
            if (!string.IsNullOrEmpty(json) && json.Length <= 262144)
                parsed = JsonSerializer.Deserialize(json, OmniJsonSerializerContext.Default.DictionaryStringInt64);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or JsonException or OperationCanceledException) { }
        lock (_sync)
        {
            if (state.Version == version && !state.Loaded)
            {
                state.Map = (parsed ?? []).Where(x => x.Value > 0 && x.Key.Length <= 1024)
                    .OrderByDescending(x => x.Value).Take(100).ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
                state.Loaded = true;
            }
            return Snapshot(state);
        }
    }

    /// <summary>Marks a label as most recent and persists the bounded map.</summary>
    public async Task RecordAsync(string ns, string? label)
    {
        if (string.IsNullOrEmpty(label)) return;
        ArgumentNullException.ThrowIfNull(ns);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(label.Length, 1024);
        CommandHistoryState initialState;
        long clearVersion;
        lock (_sync) { initialState = GetState(ns); clearVersion = initialState.ClearVersion; }
        await LoadAsync(ns);
        CommandHistoryState state;
        long version;
        string json;
        lock (_sync)
        {
            state = GetState(ns);
            if (!ReferenceEquals(state, initialState) || state.ClearVersion != clearVersion) return;
            long counter = state.Map.Count == 0 ? 0 : state.Map.Values.Max();
            if (counter == long.MaxValue)
            {
                long rank = 0;
                state.Map = state.Map.OrderBy(x => x.Value).ToDictionary(x => x.Key, _ => ++rank, StringComparer.Ordinal);
                counter = rank;
            }
            state.Map[label] = counter + 1;
            while (state.Map.Count > 100) state.Map.Remove(state.Map.MinBy(x => x.Value).Key);
            state.Loaded = true;
            version = ++state.Version;
            json = JsonSerializer.Serialize(state.Map, OmniJsonSerializerContext.Default.DictionaryStringInt64);
        }
        await PersistAsync(ns, state, version, json);
    }

    /// <summary>Clears memory immediately, invalidating pending loads before removing persisted history.</summary>
    public async Task ClearAsync(string ns)
    {
        ArgumentNullException.ThrowIfNull(ns);
        CommandHistoryState state;
        long version;
        lock (_sync)
        {
            state = GetState(ns);
            state.Map.Clear();
            state.ClearVersion++;
            state.Loaded = true;
            version = ++state.Version;
        }
        await PersistAsync(ns, state, version, null);
    }

    private async Task PersistAsync(string ns, CommandHistoryState state, long version, string? json)
    {
        await _writeGate.WaitAsync();
        try
        {
            lock (_sync)
            {
                if (state.Version != version || !_states.TryGetValue(ns, out var current) || !ReferenceEquals(current, state)) return;
            }
            if (json is null) await _js.InvokeVoidAsync("storageRemove", StorageKey(ns));
            else await _js.InvokeVoidAsync("storageSet", StorageKey(ns), json);
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException or OperationCanceledException) { }
        finally { _writeGate.Release(); }
    }

    private CommandHistoryState GetState(string ns)
    {
        if (!_states.TryGetValue(ns, out var state))
        {
            if (_states.Count >= 128) _states.Remove(_states.MinBy(x => x.Value.LastAccess).Key);
            state = new();
            _states.Add(ns, state);
        }
        state.LastAccess = ++_access;
        return state;
    }

    private static IReadOnlyDictionary<string, long> Snapshot(CommandHistoryState state)
        => new ReadOnlyDictionary<string, long>(new Dictionary<string, long>(state.Map, StringComparer.Ordinal));
}
