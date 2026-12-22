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
                if (level >= Math.Clamp(MaxDepth, 1, 256)) return;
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
                bool complete = check;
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
