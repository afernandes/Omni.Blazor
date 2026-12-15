namespace Omni.Blazor.Models;

internal static class ThemePresetCatalog
{
    internal static string Key(ThemePreset preset) => preset switch
    {
        ThemePreset.Classic => "classic",
        _ => throw new ArgumentOutOfRangeException(nameof(preset))
    };

    internal static ThemePreset Parse(string? key) => key switch
    {
        _ => ThemePreset.Classic
    };

    internal static string Accent(ThemePreset preset) => preset switch
    {
        _ => "amber"
    };

    internal static LayoutDensity Density(string? key) => key?.ToLowerInvariant() switch
    {
        "compact" => LayoutDensity.Compact,
        "spacious" => LayoutDensity.Spacious,
        _ => LayoutDensity.Comfortable
    };
}
