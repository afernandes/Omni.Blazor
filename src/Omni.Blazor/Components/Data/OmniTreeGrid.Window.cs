using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Render a scrolling window of fixed-height rows. Use single-line templates.</summary>
    [Parameter] public bool Virtualize { get; set; }

    /// <summary>Maximum number of full rows in the virtual viewport, between 1 and 100.</summary>
    [Parameter] public int ViewportRows { get; set; } = 12;

    private const int RowHeight = 48;
    private const int Overscan = 4;
    private DotNetObjectReference<OmniTreeGrid<TItem>>? _receiver;
    private int _first;
    private int _windowRevision;
    private bool _resetScroll;

    private void ResetViewport()
    {
        _windowRevision++;
        _resetScroll = Virtualize;
        _first = 0;
        _pendingFocus = null;
    }

    private int? _pendingFocus;
    private bool Windowed => Virtualize;
    private int Capacity => Math.Clamp(ViewportRows, 1, 100);
    private int First => Math.Clamp(_first, 0, Math.Max(0, Rows.Count - Capacity));
    private int Start => Windowed ? Math.Max(0, First - Overscan) : 0;
    private int End => Windowed ? Math.Min(Rows.Count, First + Capacity + Overscan) : Rows.Count;

    /// <summary>Receives the scroll position from the scoped tree grid listener.</summary>
    [JSInvokable]
    public void SetTreeViewport(int first)
    {
        if (IsDisposed || !Windowed) return;
        var previous = First;
        _first = Math.Clamp(first, 0, Math.Max(0, Rows.Count - Capacity));
        if (previous != First) StateHasChanged();
    }

    /// <summary>Apply a browser scroll only to the keyboard window that produced it.</summary>
    [JSInvokable]
    public void ApplyTreeScroll(int first, int revision)
    {
        if (revision == _windowRevision) SetTreeViewport(first);
    }

    private void MoveWindowFocus(int index, string key)
    {
        int target = key switch
        {
            "Home" => 0,
            "End" => Rows.Count - 1,
            "ArrowDown" => index + 1,
            "ArrowUp" => index - 1,
            "ArrowRight" when index + 1 < Rows.Count && Rows[index + 1].Level > Rows[index].Level => index + 1,
            "ArrowLeft" => ParentIndex(index),
            _ => -1
        };
        if ((uint)target >= (uint)Rows.Count) return;
        FocusWindowRow(target);
    }

    private void FocusWindowRow(int target)
    {
        _focusedRow = Rows[target].Key;
        _first = Math.Clamp(First, target - Capacity + 1, target);
        _windowRevision++;
        _pendingFocus = target;
    }

    private int ParentIndex(int index)
    {
        for (int i = index - 1; i >= 0; i--)
            if (Rows[i].Level < Rows[index].Level) return i;
        return -1;
    }
}
