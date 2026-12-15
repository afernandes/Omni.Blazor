namespace Omni.Blazor.Models;

internal sealed record DataGridFormRecoveryEntry<TItem, TKey>(
    DataGridFormOperation Operation,
    TKey? Key,
    TItem Item,
    Guid? PendingId,
    DateTimeOffset CapturedAt)
    where TItem : class
    where TKey : notnull;
