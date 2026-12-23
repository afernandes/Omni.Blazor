namespace Omni.Blazor.Models;

internal static class GridViewNames
{
    internal static bool IsValid(string? name, int limit) =>
        !string.IsNullOrWhiteSpace(name) && name.Length <= limit && !name.Any(char.IsControl);
}
