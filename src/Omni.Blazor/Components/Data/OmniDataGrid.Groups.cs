using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    private List<GroupNode>? _serverGroups;

    private string[] GroupProperties() => IsGroupMode
        ? [.. _groupLevels.Select(level => level.Column.ResolvedPropertyName)] : [];

    private DataGridGroupViewState[] QueryGroups() => IsGroupMode
        ? [.. _groupLevels.Select(level => new DataGridGroupViewState(level.Column.ResolvedPropertyName, level.Interval))] : [];

    private List<GroupNode> ReadServerGroups(IReadOnlyList<GroupResult<TItem>> page, int top)
    {
        var remaining = Math.Max(1, MaxGroups);
        var rows = top;
        _groupLimitReached = false;
        return ReadLevel(page, 0);

        List<GroupNode> ReadLevel(IReadOnlyList<GroupResult<TItem>> groups, int level)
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
                bool leaf = level == _groupLevels.Count - 1;
                if (leaf == (group.Children is { Count: > 0 }) || group.Items.Count > top || group.TotalCount < group.Items.Count)
                    throw new InvalidOperationException("Invalid group depth, count or page size.");
                if (leaf && (rows -= group.Items.Count) < 0)
                    throw new InvalidOperationException("Group rows exceed the requested window.");
                var children = leaf ? null : ReadLevel(group.Children!, level + 1);
                result.Add(new GroupNode(spec.Column, group.Key, group.TotalCount ?? group.Items.Count,
                    level, group.Items, children, spec.Interval, IsNestedLevel(level), true, group.Aggregates));
            }
            return result;
        }
    }
}
