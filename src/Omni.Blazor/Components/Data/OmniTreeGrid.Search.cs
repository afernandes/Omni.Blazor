using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Returns complete root-to-match paths. Shared ancestors use identical stable keys.</summary>
    [Parameter] public Func<string, CancellationToken, ValueTask<IReadOnlyList<IReadOnlyList<TItem>>>>? SearchProvider { get; set; }

    private CancellationTokenSource? _search;
    private string? _query;
    private bool _searchFailed;

    private void ClearSearch()
    {
        var previous = _search;
        _search = null;
        _searchRows = null;
        _searchFailed = false;
        _query = null;
        InvalidateSummary();
        previous?.Cancel();
    }

    /// <summary>Show bounded remote paths. Empty search restores the original tree and its expansion.</summary>
    public async Task SearchAsync(string? text, CancellationToken cancellationToken = default)
    {
        if (IsDisposed || _pending.Count > 0 || _committing || _changing || _editKey is not null) return;
        var provider = SearchProvider;
        ClearSearch();
        ResetViewport();
        if (QueryProvider is not null)
        {
            _query = GridFilterRules.Search(text);
            ResetRoots();
            await LoadMoreRootsAsync(cancellationToken);
            return;
        }
        if (provider is null || string.IsNullOrWhiteSpace(text))
        {
            StateHasChanged();
            return;
        }
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _search = source;
        _query = text.Trim();
        StateHasChanged();
        try
        {
            var paths = await provider(_query, source.Token);
            if (_search != source || source.IsCancellationRequested || IsDisposed) return;
            _searchRows = FlattenPaths(paths);
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { }
        catch (Exception error)
        {
            if (_search == source && !source.IsCancellationRequested && !IsDisposed)
            {
                _searchFailed = true;
                _searchRows = [];
                await NotifyLoadFailedAsync(error);
            }
        }
        finally
        {
            if (_search == source)
            {
                _search = null;
                if (!IsDisposed) StateHasChanged();
            }
        }
    }

    private List<HierarchyRow<TItem>> FlattenPaths(IReadOnlyList<IReadOnlyList<TItem>> paths)
    {
        int limit = Math.Clamp(MaxVisibleRows, 1, 100_000);
        if (paths.Count > limit) throw new InvalidOperationException("Too many paths.");
        var roots = new List<object>();
        var nodes = new Dictionary<object, (TItem Item, object? Parent, List<object> Children)>();
        foreach (var path in paths)
        {
            if (path.Count < 1 || path.Count > Math.Clamp(MaxDepth, 1, 256))
                throw new InvalidOperationException("Invalid path depth.");
            object? parent = null;
            foreach (var item in path)
            {
                var key = _hierarchy.GetKey(item);
                if (nodes.TryGetValue(key, out var node))
                {
                    if (!Equals(node.Parent, parent)) throw new InvalidOperationException("Ambiguous path.");
                }
                else
                {
                    if (nodes.Count >= limit) throw new InvalidOperationException("Too many nodes.");
                    nodes.Add(key, (item, parent, []));
                    (parent is null ? roots : nodes[parent].Children).Add(key);
                }
                parent = key;
            }
        }
        var result = new List<HierarchyRow<TItem>>(nodes.Count);
        void Append(object key, int level)
        {
            var node = nodes[key];
            result.Add(new(node.Item, key, level, node.Children.Count > 0, result.Count));
            foreach (var child in node.Children) Append(child, level + 1);
        }
        foreach (var root in roots) Append(root, 0);
        return result;
    }
}
