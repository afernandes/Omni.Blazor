namespace Omni.Blazor.Models;

/// <summary>Use OperationId as a server idempotency key and compare revisions within the write transaction.</summary>
public sealed record TreeGridCommit<TItem>(Guid OperationId, IReadOnlyList<TItem> Items,
    IReadOnlyDictionary<object, object> Versions);
