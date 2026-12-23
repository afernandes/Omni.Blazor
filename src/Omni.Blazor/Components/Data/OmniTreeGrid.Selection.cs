using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Enable multiple selection by stable key. Propagation covers loaded records only.</summary>
    [Parameter] public bool Multiple { get; set; }

    /// <summary>Initial or controlled keys. Replace the collection to override the current selection.</summary>
    [Parameter] public IReadOnlyCollection<object>? SelectedKeys { get; set; }

    /// <summary>Receives the keys selected after a row or branch toggle.</summary>
    [Parameter] public EventCallback<IReadOnlyCollection<object>> SelectedKeysChanged { get; set; }

    /// <summary>Toggle loaded descendants and recompute ancestor selection.</summary>
    [Parameter] public bool CascadeSelection { get; set; }

    private HashSet<object> _selectedKeys = [];

    private HashSet<object>? PartialBranches()
    {
        if (!Multiple || !CascadeSelection || _searchRows is not null || _selectedKeys.Count == 0) return null;
        var partial = new HashSet<object>();
        var seen = new HashSet<object>();
        int budget = Math.Clamp(MaxVisibleRows, 1, 100_000);
        bool Visit(TItem item, int depth)
        {
            var key = _hierarchy.GetKey(item);
            if (!seen.Add(key)) return false;
            if (_selectedKeys.Contains(key)) return true;
            if (depth >= Math.Clamp(MaxDepth, 1, 256) || HasChildren?.Invoke(item) == false) return false;
            foreach (var child in _hierarchy.LoadedChildren(item))
            {
                if (--budget < 0) break;
                if (child is not null && Visit(child, depth + 1)) partial.Add(key);
            }
            return partial.Contains(key);
        }
        foreach (var row in Rows)
        {
            if (budget < 0) break;
            if (row.Level == 0) Visit(row.Item, 1);
        }
        return partial;
    }

    private async Task InheritRemoteSelectionAsync()
    {
        if (!Multiple || !CascadeSelection || _selectedKeys.Count == 0 || _searchRows is not null ||
            (ChildrenProvider is null && _hierarchy.PageProvider is null)) return;

        bool changed = false;
        foreach (var row in Rows)
        {
            if (!_selectedKeys.Contains(row.Key)) continue;
            foreach (var child in _hierarchy.LoadedChildren(row.Item))
                if (child is not null) changed |= _selectedKeys.Add(_hierarchy.GetKey(child));
        }
        if (changed) await SelectedKeysChanged.InvokeAsync(Array.AsReadOnly(_selectedKeys.ToArray()));
    }

    private async Task ToggleSelectionAsync(TItem item)
    {
        var key = _hierarchy.GetKey(item);
        var selected = new HashSet<object>(_selectedKeys);
        bool check = !selected.Contains(key);
        void Set(object value, bool enabled)
        {
            if (enabled) selected.Add(value);
            else selected.Remove(value);
        }

        Set(key, check);
        if (CascadeSelection && _searchRows is null)
        {
            var seen = new HashSet<object> { key };
            int budget = Math.Clamp(MaxVisibleRows, 1, 100_000);
            void Visit(TItem parent, int level)
            {
                if (level >= Math.Clamp(MaxDepth, 1, 256) || HasChildren?.Invoke(parent) == false) return;
                foreach (var child in _hierarchy.LoadedChildren(parent))
                {
                    if (--budget < 0) return;
                    if (child is null) continue;
                    var childKey = _hierarchy.GetKey(child);
                    if (!seen.Add(childKey)) continue;
                    Set(childKey, check);
                    Visit(child, level + 1);
                }
            }
            Visit(item, 1);
            if (budget < 0) return;
            for (int i = ParentIndex(RowIndex(key)); i >= 0; i = ParentIndex(i))
            {
                bool complete = check && !_hierarchy.HasPendingChildren(Rows[i].Key);
                foreach (var child in _hierarchy.LoadedChildren(Rows[i].Item))
                {
                    if (--budget < 0) return;
                    if (child is not null && !selected.Contains(_hierarchy.GetKey(child)))
                    {
                        complete = false;
                        break;
                    }
                }
                Set(Rows[i].Key, complete);
            }
        }
        _selectedKeys = selected;
        await SelectedKeysChanged.InvokeAsync(Array.AsReadOnly(selected.ToArray()));
    }
}
