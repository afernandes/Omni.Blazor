namespace Omni.Blazor.Models;

internal static class ThemeAccents
{
    internal static readonly IReadOnlyList<string> All = Array.AsReadOnly<string>(
    [
        "amber", "emerald", "blue", "violet", "crimson", "rose",
        "orange", "teal", "cyan", "indigo", "fuchsia", "lime"
    ]);

    internal static string Normalize(string? accent) => All.Contains(accent) ? accent! : "amber";
}
