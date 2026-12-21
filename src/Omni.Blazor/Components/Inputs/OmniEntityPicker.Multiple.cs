using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Components;

public partial class OmniEntityPicker<TItem, TKey>
{
    /// <summary>Bind SelectedKeys instead of Value. Each selection takes effect immediately and keeps the panel open.</summary>
    [Parameter] public bool Multiple { get; set; }

    /// <summary>Ordered stable keys selected across pages in multiple mode.</summary>
    [Parameter] public IReadOnlyList<TKey>? SelectedKeys { get; set; }

    /// <summary>Raised with an independent snapshot when the selection changes.</summary>
    [Parameter] public EventCallback<IReadOnlyList<TKey>> SelectedKeysChanged { get; set; }

    /// <summary>Collection property to notify in an EditContext when using multiple selection.</summary>
    [Parameter] public Expression<Func<IReadOnlyList<TKey>?>>? SelectedKeysExpression { get; set; }

    /// <summary>Resolve a remote selection in a single cancellable operation. Unresolved keys retain their labels as keys.</summary>
    [Parameter] public Func<IReadOnlyList<TKey>, CancellationToken, ValueTask<IReadOnlyList<TItem>>>? ResolveItems { get; set; }

    private TKey[] _keys = [];
    private HashSet<TItem> _picked = [];
    private Dictionary<TKey, TItem> _resolved = [];
    private bool _multipleActive;
    private (object?, Delegate?, Delegate?, Delegate?) _multiSource;

    private void SynchronizeKeys()
    {
        var source = (Items, DataProvider, ResolveItems, KeySelector);
        var keys = SelectedKeys?.Distinct().ToArray() ?? [];
        if (_multipleActive && _multiSource.Equals(source) && _keys.SequenceEqual(keys)) return;
        CancelResolveOperation();
        _multipleActive = true;
        _multiSource = source;
        _keys = keys;
        _resolveError = null;
        _selectedItem = null;
        _picked = new HashSet<TItem>(EqualityComparer<TItem>.Create(
            (x, y) => x is null || y is null ? ReferenceEquals(x, y) : KeysEqual(KeySelector(x), KeySelector(y)),
            item => KeySelector(item).GetHashCode()));
        _resolved = [];
        if (keys.Length == 0) return;
        if (Items is not null)
        {
            var missing = keys.ToHashSet();
            foreach (var item in Items)
            {
                var key = KeySelector(item);
                if (missing.Remove(key)) _resolved.Add(key, item);
                if (missing.Count == 0) break;
            }
            _picked.UnionWith(_resolved.Values);
        }
        else if (ResolveItems is { } resolve)
            StartOperation((op, version) => ResolveManyAsync(keys, resolve, op, version));
    }

    private async Task ResolveManyAsync(TKey[] keys,
        Func<IReadOnlyList<TKey>, CancellationToken, ValueTask<IReadOnlyList<TItem>>> resolve,
        CancellationTokenSource operation, long version)
    {
        try
        {
            var items = await resolve(Array.AsReadOnly(keys), operation.Token);
            if (!IsCurrentResolve(operation, version)) return;
            var requested = keys.ToHashSet();
            var resolved = items.ToDictionary(KeySelector);
            if (resolved.Keys.Any(key => !requested.Contains(key)))
                throw new InvalidOperationException("Resolver returned an unrequested key.");
            _resolved = resolved;
            _picked.UnionWith(resolved.Values);
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested) { }
        catch (Exception error)
        {
            if (!IsCurrentResolve(operation, version)) return;
            _resolveError = error;
            if (ResolveFailed.HasDelegate) await ResolveFailed.InvokeAsync(error);
        }
        finally
        {
            bool render = false;
            lock (_resolveSync)
            {
                if (ReferenceEquals(_resolveOperation, operation))
                {
                    _resolveOperation = null;
                    _resolving = false;
                    render = true;
                }
            }
            operation.Dispose();
            if (render && Volatile.Read(ref _pickerDisposeState) == 0) await InvokeAsync(StateHasChanged);
        }
    }

    private string MultipleText() => string.Join(", ", _keys.Select(key =>
        _resolved.TryGetValue(key, out var item) ? TextSelector(item) : key.ToString()));

    private async Task OnPickedAsync(HashSet<TItem> items)
    {
        if (!Multiple || Disabled || ReadOnly) return;
        CancelResolveOperation();
        _resolveError = null;
        var selected = items.ToDictionary(KeySelector);
        _keys = [.. _keys.Where(key => !_resolved.ContainsKey(key) || selected.ContainsKey(key)).Union(selected.Keys)];
        _resolved = selected;
        await SelectedKeysChanged.InvokeAsync(Array.AsReadOnly(_keys));
        if (SelectedKeysExpression is not null)
            EditContext?.NotifyFieldChanged(FieldIdentifier.Create(SelectedKeysExpression));
    }
}
