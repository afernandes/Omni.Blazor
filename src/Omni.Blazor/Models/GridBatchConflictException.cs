namespace Omni.Blazor.Models;

/// <summary>Throw from CellsPasted when an atomic update was rejected by optimistic concurrency.</summary>
public sealed class GridBatchConflictException(int row, int column, string message) : Exception(message)
{
    public int Row { get; } = row;
    public int Column { get; } = column;
}
