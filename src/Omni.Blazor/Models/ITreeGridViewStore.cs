namespace Omni.Blazor.Models;

/// <summary>Optional authenticated storage for named presentations. Replace the collection atomically per user and screen.</summary>
public interface ITreeGridViewStore
{
    ValueTask<Dictionary<string, TreeGridLayout>?> LoadAsync(string key, CancellationToken token);
    ValueTask<bool> SaveAsync(string key, IReadOnlyDictionary<string, TreeGridLayout> views, CancellationToken token);
}
