namespace Omni.Blazor.Models;

/// <summary>Zero-based cell or row error. For conflicts, provide the current cell text and immutable server revision.</summary>
public sealed record GridBatchIssue(int Row, int? Column, string Message, string? ServerText = null, object? Revision = null);
