namespace Omni.Blazor.Models;

internal static class ThemePresetCatalog
{
    internal static string Key(ThemePreset preset) => preset switch
    {
        ThemePreset.Classic => "classic",
        ThemePreset.Oceano => "oceano",
        ThemePreset.Ambar => "ambar",
        ThemePreset.Grafite => "grafite",
        ThemePreset.Farol => "farol",
        ThemePreset.Jade => "jade",
        ThemePreset.Metronic => "metronic",
        _ => throw new ArgumentOutOfRangeException(nameof(preset))
    };

    internal static ThemePreset Parse(string? key) => key switch
    {
        "oceano" => ThemePreset.Oceano,
        "ambar" => ThemePreset.Ambar,
        "grafite" => ThemePreset.Grafite,
        "farol" => ThemePreset.Farol,
        "jade" => ThemePreset.Jade,
        "metronic" => ThemePreset.Metronic,
        _ => ThemePreset.Classic
    };

    internal static string Accent(ThemePreset preset) => preset switch
    {
        ThemePreset.Metronic => "blue",
        ThemePreset.Oceano => "blue",
        ThemePreset.Grafite => "indigo",
        ThemePreset.Farol => "blue",
        ThemePreset.Jade => "emerald",
        _ => "amber"
    };

    internal static LayoutDensity Density(string? key) => key?.ToLowerInvariant() switch
    {
        "compact" => LayoutDensity.Compact,
        "spacious" => LayoutDensity.Spacious,
        _ => LayoutDensity.Comfortable
    };
}
