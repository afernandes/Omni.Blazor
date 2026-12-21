namespace Omni.Blazor.Models;

/// <summary>Local source occurrences in input order, or remote keys used to request detail records.</summary>
public sealed record PivotDrillThrough<TItem>(string Row, string Column, string Measure, object? Value,
    IReadOnlyList<TItem> Records, string? RowId = null, string? ColumnId = null, string? ParentId = null)
{
    /// <summary>Snapshot of axes and filters used to query the selected records.</summary>
    public PivotConfiguration? Configuration { get; init; }
}
