namespace Omni.Blazor.Models;

/// <summary>Atomic request for one page. Use OperationId for deduplication and map page rows to authorized record keys.</summary>
public sealed record GridBatchCommit<TItem>(Guid OperationId, IReadOnlyList<DataGridCellChange<TItem>> Cells,
    IReadOnlyDictionary<int, object> Versions);
