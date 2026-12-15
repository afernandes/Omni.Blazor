namespace Omni.Blazor.Models;

/// <summary>
/// Optional persistence contract for providers that can correlate a write with
/// a subsequent status query. The form uses PersistAsync instead of its CRUD delegates.
/// </summary>
public interface ITrackedDataGridFormProvider<TItem, TKey> : IDataGridFormProvider<TItem, TKey>
    where TItem : class
    where TKey : notnull
{
    /// <summary>Dispatch once using the supplied Id. Return OutcomeUnknown when no receipt is available.</summary>
    ValueTask<DataGridFormMutationResult<TItem>> PersistAsync(
        DataGridFormMutation<TItem, TKey> mutation,
        CancellationToken cancellationToken);
}
