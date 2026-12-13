namespace Omni.Blazor.Services;

/// <summary>Override to persist UI preferences on a server. Enforce user and tenant authorization in the implementation.</summary>
public interface IWorkspacePresetStore
{
    ValueTask<bool> WriteAsync(string key, string? value, CancellationToken token = default);
    ValueTask<string?> ReadAsync(string key, CancellationToken token = default);
}
