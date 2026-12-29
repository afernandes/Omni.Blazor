namespace Omni.Blazor.Models;

/// <summary>All results matching a provider query except the specified keys. Revalidate the query and permissions server-side.</summary>
public sealed record OptionResultSelection<TValue>(
    string? Search, long ProviderVersion, int TotalCount, IReadOnlyList<TValue> ExcludedKeys)
{
    /// <summary>Number of selected results in the original snapshot.</summary>
    public int SelectedCount => Math.Max(0, TotalCount - ExcludedKeys.Count);
}
