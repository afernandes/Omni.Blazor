namespace Omni.Blazor.Services;

internal sealed class CommandHistoryState
{
    public Dictionary<string, long> Map { get; set; } = new(StringComparer.Ordinal);
    public bool Loaded { get; set; }
    public long Version { get; set; }
    public long ClearVersion { get; set; }
    public long LastAccess { get; set; }
}
