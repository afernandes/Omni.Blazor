namespace Omni.Blazor.Spreadsheet;

/// <summary>A bounded sequence of reversible exchanges. A move between sheets shares a single entry.</summary>
internal sealed class SheetHistory
{
    private readonly List<SheetChange> _undo = [];
    private readonly List<SheetChange> _redo = [];

    public bool CanUndo => Ready(_undo, false);
    public bool CanRedo => Ready(_redo, true);

    private static bool Ready(List<SheetChange> stack, bool redo) =>
        stack.Count > 0 && stack[^1].Owners.All(owner =>
        {
            var other = redo ? owner._redo : owner._undo;
            return other.Count > 0 && other[^1] == stack[^1];
        }) && stack[^1].Exchange is not null;

    public void Record(Action exchange, SheetHistory? peer = null)
    {
        var change = new SheetChange(peer is null ? [this] : [this, peer], exchange);
        exchange();
        foreach (var owner in change.Owners)
        {
            Clear(owner._redo);
            if (owner._undo.Count == 10)
            {
                owner._undo[0].Exchange = null;
                owner._undo.RemoveAt(0);
            }
            owner._undo.Add(change);
        }
    }

    public void Move(bool redo)
    {
        var stack = redo ? _redo : _undo;
        if (!Ready(stack, redo)) return;
        var change = stack[^1];
        change.Exchange!();
        foreach (var owner in change.Owners)
        {
            var from = redo ? owner._redo : owner._undo;
            from.RemoveAt(from.Count - 1);
            (redo ? owner._undo : owner._redo).Add(change);
        }
    }

    private static void Clear(List<SheetChange> stack)
    {
        foreach (var change in stack) change.Exchange = null;
        stack.Clear();
    }

    public void ForgetHistory()
    {
        Clear(_undo);
        Clear(_redo);
    }
}
