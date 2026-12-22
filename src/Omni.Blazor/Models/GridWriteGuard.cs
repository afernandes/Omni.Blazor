namespace Omni.Blazor.Models;

/// <summary>Prevent a second write until the application has reconciled the first operation.</summary>
internal sealed class GridWriteGuard
{
    internal Guid? Pending { get; private set; }

    internal void Block(Guid id) => Pending = id;

    internal bool Confirm(Guid id)
    {
        if (Pending != id) return false;
        Pending = null;
        return true;
    }
}
