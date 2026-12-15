namespace Omni.Blazor.Models;

/// <summary>
/// One attempt to persist a grid change. Use Id as the idempotency key and retain it
/// when checking the outcome. Key is unspecified for creation.
/// </summary>
public sealed record DataGridFormMutation<TItem, TKey>(
    Guid Id,
    DataGridFormOperation Operation,
    TKey? Key,
    TItem Item)
    where TItem : class
    where TKey : notnull;
