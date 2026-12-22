using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

internal sealed class TreeGridTestViewStore : ITreeGridViewStore
{
    public bool Reject { get; set; }

    public ValueTask<Dictionary<string, TreeGridLayout>?> LoadAsync(string key, CancellationToken token)
        => ValueTask.FromResult<Dictionary<string, TreeGridLayout>?>(new()
        {
            [key] = new([], null, ["Código", "Nome"]) { IsDefault = true }
        });

    public ValueTask<bool> SaveAsync(string key, IReadOnlyDictionary<string, TreeGridLayout> views, CancellationToken token)
        => ValueTask.FromResult(!Reject && views.ContainsKey(key));
}
