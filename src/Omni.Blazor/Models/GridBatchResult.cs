namespace Omni.Blazor.Models;

/// <summary>Outcome of the complete atomic batch. Successful partial writes are unsupported.</summary>
public sealed record GridBatchResult(GridBatchStatus Status, string? Message = null, IReadOnlyList<GridBatchIssue>? Issues = null);
