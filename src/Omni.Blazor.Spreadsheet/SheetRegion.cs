namespace Omni.Blazor.Spreadsheet;

/// <summary>Inclusive rectangle in zero-based worksheet coordinates.</summary>
public readonly record struct SheetRegion(CellAddress Start, CellAddress End)
{
    public bool Contains(CellAddress address) =>
        address.Row >= Start.Row && address.Row <= End.Row &&
        address.Column >= Start.Column && address.Column <= End.Column;
}
