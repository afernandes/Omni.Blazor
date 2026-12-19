namespace Omni.Blazor.Interactions;

public sealed class RecoveryRow
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public int Version { get; init; }
    public RecoveryRow Copy() => new() { Id = Id, Name = Name, Version = Version };
}
