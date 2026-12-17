namespace Omni.Blazor.Models;

/// <summary>A host-owned, detached checkpoint. Reauthorize its owner, source and row before importing.</summary>
public sealed record DataGridFormRecoveryEntry<TItem, TKey>(
    DataGridFormOperation Operation,
    TKey? Key,
    TItem Item,
    Guid? PendingId,
    DateTimeOffset CapturedAt,
    string? OriginalVersion = null)
    where TItem : class
    where TKey : notnull;
