namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    private string[] _groups = [];
    private readonly Dictionary<int, (int Start, int End)> _starts = [];
    private readonly List<(object? Parent, string Path)> _headers = [];
    private readonly Dictionary<(object? Parent, string Path), (string Label, int Count)> _buckets = [];
    private readonly HashSet<(object? Parent, string Path)> _collapsed = [];

    /// <summary>Group siblings by one field or pass null to clear all grouping.</summary>
    public bool GroupByColumn(string? title) => GroupByColumns(title is null ? [] : [title]);

    /// <summary>Group siblings by up to eight ordered fields. Each parent has independent groups.</summary>
    public bool GroupByColumns(params string[] fields)
    {
        if (!CanAnalyze || !ValidGroups(fields)) return false;
        SetGroups(fields);
        RefreshAnalysis();
        StateHasChanged();
        return true;
    }

    private bool ValidGroups(string[] fields) =>
        fields is { Length: <= 8 } && ValidNames(fields) && fields.All(ValidField);

    private void SetGroups(string[] fields)
    {
        _groups = [.. fields];
        _collapsed.Clear();
        _headers.Clear();
        _starts.Clear();
        _buckets.Clear();
    }

    private void ToggleGroupField(string id) =>
        GroupByColumns(_groups.Contains(id) ? _groups.Where(field => field != id).ToArray() : [.. _groups, id]);

    private string GroupLabel(string field, TItem item) =>
        Convert.ToString(ReadField(field, item), FormattingCulture) ?? string.Empty;

    // LINQ projects each key once per row, independent of the number of comparisons.
    private IOrderedEnumerable<TItem> OrderGroups(IEnumerable<TItem> items)
    {
        var ordered = items.OrderBy(item => GroupLabel(_groups[0], item), StringComparer.OrdinalIgnoreCase);
        for (int i = 1; i < _groups.Length; i++)
        {
            var field = _groups[i];
            ordered = ordered.ThenBy(item => GroupLabel(field, item), StringComparer.OrdinalIgnoreCase);
        }
        return ordered;
    }

    private void ProjectGroups(List<HierarchyRow<TItem>> rows)
    {
        _headers.Clear();
        _starts.Clear();
        _buckets.Clear();
        var parents = new object?[257];
        int write = 0;
        int hiddenLevel = int.MaxValue;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Level > hiddenLevel) continue;
            hiddenLevel = int.MaxValue;
            parents[row.Level + 1] = row.Key;
            string path = "";
            string caption = "";
            int start = _headers.Count;
            foreach (var field in _groups)
            {
                var label = GroupLabel(field, row.Item);
                var normalized = label.ToUpperInvariant();
                path = _groups.Length == 1 ? normalized : $"{path}{normalized.Length}:{normalized}";
                caption += (caption.Length == 0 ? "" : " / ") + (label.Length == 0 ? Texts.EmptyGroup : label);
                var key = (parents[row.Level], path);
                if (_buckets.TryGetValue(key, out var group))
                    _buckets[key] = (group.Label, group.Count + 1);
                else
                {
                    _buckets.Add(key, (caption, 1));
                    _headers.Add(key);
                }
                if (_collapsed.Contains(key))
                {
                    hiddenLevel = row.Level;
                    break;
                }
            }
            if (hiddenLevel == row.Level) continue;
            if (start < _headers.Count) _starts.Add(write, (start, _headers.Count));
            rows[write] = row with { Index = write };
            write++;
        }
        rows.RemoveRange(write, rows.Count - write);
    }

    private void ToggleBucket((object? Parent, string Path) key)
    {
        if (!CanAnalyze || !_buckets.ContainsKey(key)) return;
        if (!_collapsed.Remove(key)) _collapsed.Add(key);
        ResetViewport();
        _hierarchy.RefreshView();
        StateHasChanged();
    }
}
