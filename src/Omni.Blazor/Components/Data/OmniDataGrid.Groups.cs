using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    private List<GroupNode>? _serverGroups;

    private static IReadOnlyDictionary<string, object?>? SnapshotAggregates(IReadOnlyDictionary<string, object?>? values)
        => values is null ? null : new Dictionary<string, object?>(values,
            values is Dictionary<string, object?> map ? map.Comparer : StringComparer.Ordinal);

    private string[] GroupProperties() => IsGroupMode
        ? [.. _groupLevels.Select(level => level.Column.ResolvedPropertyName)] : [];

    private DataGridGroupViewState[] QueryGroups() => IsGroupMode
        ? [.. _groupLevels.Select(level => new DataGridGroupViewState(level.Column.ResolvedPropertyName, level.Interval))] : [];

    private List<GroupNode> ReadServerGroups(IReadOnlyList<GroupResult<TItem>> page, int top)
    {
        var remaining = Math.Max(1, MaxGroups);
        var rows = top;
        _groupLimitReached = false;
        return ReadLevel(page, 0, []);

        List<GroupNode> ReadLevel(IReadOnlyList<GroupResult<TItem>> groups, int level, IReadOnlyList<object?> ancestors)
        {
            var spec = _groupLevels[level];
            var result = new List<GroupNode>();
            var keys = new HashSet<object?>();
            foreach (var group in groups)
            {
                if (remaining == 0)
                {
                    _groupLimitReached = true;
                    break;
                }
                remaining--;
                if (group.Property != spec.Column.ResolvedPropertyName || !keys.Add(group.Key))
                    throw new InvalidOperationException("Expected distinct group keys at the requested level.");
                IReadOnlyList<object?> path = Array.AsReadOnly<object?>([.. ancestors, group.Key]);
                if (group.Deferred)
                {
                    if (group.Items.Count != 0 || group.Children is { Count: > 0 } || group.TotalCount is not > 0)
                        throw new InvalidOperationException("Deferred groups require a count and no materialized contents.");
                    result.Add(new GroupNode(spec.Column, group.Key, group.TotalCount.Value, level, [],
                        null, spec.Interval, IsNestedLevel(level), true, SnapshotAggregates(group.Aggregates), path, true));
                    continue;
                }
                bool leaf = level == _groupLevels.Count - 1;
                if (leaf == (group.Children is { Count: > 0 }) || group.Items.Count > top || group.TotalCount < group.Items.Count)
                    throw new InvalidOperationException("Invalid group depth, count or page size.");
                if (leaf && (rows -= group.Items.Count) < 0)
                    throw new InvalidOperationException("Group rows exceed the requested window.");
                var children = leaf ? null : ReadLevel(group.Children!, level + 1, path);
                int represented = Math.Max(group.Items.Count, children?.Sum(child => child.Count) ?? 0);
                if (group.TotalCount < represented)
                    throw new InvalidOperationException("Group total cannot be smaller than its children.");
                result.Add(new GroupNode(spec.Column, group.Key, group.TotalCount ?? represented,
                    level, group.Items, children, spec.Interval, IsNestedLevel(level), true, SnapshotAggregates(group.Aggregates), path));
            }
            return result;
        }
    }

    private readonly List<IReadOnlyList<object?>> _expandedRemoteGroups = [];
    private (long Shape, long Version, string? Search, int Skip, GridDataProvider<TItem>? Provider) _expansionScope;

    private IReadOnlyList<IReadOnlyList<object?>> ExpansionRequest(int skip)
    {
        var scope = (_shapeMutation, QueryVersion, _search, skip, DataProvider);
        if (_expansionScope != scope)
        {
            _expandedRemoteGroups.Clear();
            _expansionScope = scope;
        }
        return _expandedRemoteGroups.ToArray();
    }

    private async Task ToggleGroupAsync(GroupNode node, string path)
    {
        if (node.KeyPath is { } keys && (node.Deferred ||
            _expandedRemoteGroups.Any(current => current.SequenceEqual(keys))))
        {
            _expandedRemoteGroups.RemoveAll(current => current.Take(keys.Count).SequenceEqual(keys));
            if (node.Deferred)
            {
                if (_expandedRemoteGroups.Count >= Math.Max(1, MaxGroups)) return;
                _expandedRemoteGroups.Add(keys);
            }
            _collapsedGroups.Remove(path);
            await ApplyAndRenderAsync();
            return;
        }
        ToggleGroup(path);
    }
}
