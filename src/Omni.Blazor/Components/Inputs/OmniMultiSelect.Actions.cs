using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Components;

public partial class OmniMultiSelect<TValue>
{
    /// <summary>Show an optional multiline entry for applying up to 500 distinct codes at once.</summary>
    [Parameter] public bool AllowPaste { get; set; }

    /// <summary>Local code to match when pasting. Defaults to display text.</summary>
    [Parameter] public Func<TValue, string>? PasteKey { get; set; }

    /// <summary>Resolve every distinct pasted code by key in one cancellable call. Required for remote sources.</summary>
    [Parameter] public Func<IReadOnlyList<string>, CancellationToken, ValueTask<IReadOnlyDictionary<string, TValue>>>? ResolvePastedItems { get; set; }

    /// <summary>Receives exceptions from optional choice actions.</summary>
    [Parameter] public EventCallback<Exception> ActionFailed { get; set; }

    /// <summary>Explicitly create an option for an unmatched search. The application owns validation and persistence.</summary>
    [Parameter] public Func<string, CancellationToken, ValueTask<TValue>>? CreateItem { get; set; }

    private bool CanCreate => CreateItem is not null && Searchable && Query is not null &&
        CanEditChoices && !_loading && _providerError is null &&
        (MaxSelectedItems is null || (Value?.Distinct(Comparer).Count() ?? 0) < MaxSelectedItems);

    private async Task CreateAsync()
    {
        if (!CanCreate || _action is not null || FilteredItems?.Any() == true) return;
        var create = CreateItem!;
        var term = Query!;
        var created = false;
        await AddOptionsAsync(async token => [await create(term, token)], () => created = true);
        if (created && !IsDisposed && _open && Query == term)
            await OnSearchChangedAsync(null);
    }

    private CancellationTokenSource? _action;
    private TValue[]? _pendingKeys;
    private long _choiceRevision;
    private string? _pasteText;
    private string? _actionError;
    private bool CanEditChoices => !IsDisposed && !Disabled && !ReadOnly && _excluded is null;
    private bool CanPaste => AllowPaste && CanEditChoices && (ItemsProvider is null || ResolvePastedItems is not null);

    private void CancelAction()
    {
        var previous = _action;
        _action = null;
        _pendingKeys = null;
        _actionError = null;
        previous?.Cancel();
    }

    private void EditPaste(string? text)
    {
        CancelAction();
        _pasteText = text;
    }

    private IReadOnlyDictionary<string, TValue> LocalMatches(IReadOnlyList<string> codes)
    {
        var wanted = codes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var found = new Dictionary<string, TValue>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in Items ?? [])
        {
            var code = (PasteKey?.Invoke(item) ?? ItemText(item)).Trim();
            if (wanted.Contains(code) && !found.TryAdd(code, item))
            {
                found.Remove(code);
                wanted.Remove(code);
            }
        }
        return found;
    }

    private async Task ApplyPasteAsync()
    {
        if (!CanPaste || _action is not null || string.IsNullOrWhiteSpace(_pasteText)) return;
        if (_pasteText.Length > 32768)
        {
            _actionError = Texts.InvalidChoices;
            return;
        }
        var codes = _pasteText.Split([',', ';', '\t', '\r', '\n'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(501).ToArray();
        if (codes.Length is 0 or > 500)
        {
            _actionError = Texts.InvalidChoices;
            return;
        }
        await AddOptionsAsync(async token =>
        {
            var items = ResolvePastedItems is null ? LocalMatches(codes)
                : await ResolvePastedItems(Array.AsReadOnly(codes), token);
            var resolved = new List<TValue>(codes.Length);
            foreach (var code in codes)
            {
                if (!items.TryGetValue(code, out var item)) return [];
                resolved.Add(item);
            }
            return resolved;
        }, () => _pasteText = null);
    }

    private async Task AddOptionsAsync(
        Func<CancellationToken, ValueTask<IReadOnlyList<TValue>>> resolve, Action? completed = null)
    {
        using var source = new CancellationTokenSource();
        _pendingKeys = Value?.ToArray() ?? [];
        _action = source;
        _actionError = null;
        try
        {
            IReadOnlyList<TValue> options;
            try
            {
                options = await resolve(source.Token);
            }
            catch (Exception error)
            {
                if (source.IsCancellationRequested) return;
                _actionError = Texts.LoadOptionsError;
                await ActionFailed.InvokeAsync(error);
                return;
            }
            if (source.IsCancellationRequested || !CanEditChoices) return;
            var next = Value?.ToList() ?? [];
            var keys = next.ToHashSet(Comparer);
            var count = next.Count;
            foreach (var item in options)
            {
                if (item is null || DisabledSelector?.Invoke(item) == true || BoundValue(item) is not { } key)
                {
                    _actionError = Texts.InvalidChoices;
                    return;
                }
                if (keys.Add(key)) next.Add(key);
            }
            if (options.Count == 0 || keys.Count > MaxSelectedItems)
            {
                _actionError = Texts.InvalidChoices;
                return;
            }
            _pendingKeys = null;
            completed?.Invoke();
            if (count != next.Count)
            {
                if (ItemsProvider is not null) _selectedOptions.AddRange(options);
                await OnListChangedAsync(next);
            }
        }
        finally
        {
            if (_action == source)
            {
                _pendingKeys = null;
                _action = null;
            }
        }
    }

    /// <summary>Favorite keys managed by the application. Only available, enabled choices are suggested.</summary>
    [Parameter] public IReadOnlyList<TValue>? FavoriteValues { get; set; }

    /// <summary>Recent keys supplied by the application, newest first.</summary>
    [Parameter] public IReadOnlyList<TValue>? RecentValues { get; set; }

    /// <summary>Opt in to receive up to ten recent keys after additions. No browser storage is used.</summary>
    [Parameter] public EventCallback<IReadOnlyList<TValue>> RecentValuesChanged { get; set; }

    private async Task CommitChoicesAsync(IEnumerable<TValue> next)
    {
        var revision = ++_choiceRevision;
        if (!RecentValuesChanged.HasDelegate)
        {
            await SetValueAsync(next);
            return;
        }

        var previous = new HashSet<TValue>(Value ?? [], Comparer);
        var added = next.Where(key => !previous.Contains(key)).Reverse().ToArray();
        var version = ProviderVersion;
        await SetValueAsync(next);
        if (IsDisposed || revision != _choiceRevision || version != ProviderVersion || added.Length == 0) return;
        var committed = new HashSet<TValue>(Value ?? [], Comparer);
        var recent = added.Where(committed.Contains).Concat(RecentValues ?? [])
            .Distinct(Comparer).Take(10).ToArray();
        await RecentValuesChanged.InvokeAsync(Array.AsReadOnly(recent));
    }

    private IEnumerable<(string Title, TValue Item)> Shortcuts()
    {
        if (!CanEditChoices || Query is not null)
            yield break;

        var selected = new HashSet<TValue>(Value ?? [], Comparer);
        if (selected.Count >= MaxSelectedItems) yield break;
        var favorites = FavoriteValues?.Take(10).ToArray() ?? [];
        var recent = RecentValues?.Take(10).ToArray() ?? [];
        var wanted = new HashSet<TValue>(favorites.Concat(recent), Comparer);
        wanted.ExceptWith(selected);
        if (wanted.Count == 0) yield break;
        var options = new List<(TValue Key, TValue Item)>();
        foreach (var item in ItemsProvider is null ? Items ?? [] : _availableItems)
        {
            if (BoundValue(item) is not { } key || !wanted.Remove(key)) continue;
            if (DisabledSelector?.Invoke(item) != true) options.Add((key, item));
            if (wanted.Count == 0) break;
        }

        foreach (var key in favorites.Concat(recent).Distinct(Comparer))
        {
            var index = options.FindIndex(pair => Comparer.Equals(pair.Key, key));
            if (index >= 0)
                yield return (favorites.Contains(key, Comparer) ? Texts.FavoriteChoices : Texts.Recent, options[index].Item);
        }
    }

    private Task AddShortcutAsync(TValue item) =>
        !CanEditChoices || _action is not null ? Task.CompletedTask :
            AddOptionsAsync(_ => ValueTask.FromResult<IReadOnlyList<TValue>>([item]));
}
