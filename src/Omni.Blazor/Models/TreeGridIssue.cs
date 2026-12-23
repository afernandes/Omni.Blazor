namespace Omni.Blazor.Models;

/// <summary>Server validation failure scoped to a record and optionally a stable column identifier.</summary>
public sealed record TreeGridIssue(object Key, string? Field, string Message);
