using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniTheme
{
    /// <summary>
    /// Initial accent. 12 cores suportadas: <c>amber</c> (default), <c>emerald</c>,
    /// <c>blue</c>, <c>violet</c>, <c>crimson</c>, <c>rose</c>, <c>orange</c>,
    /// <c>teal</c>, <c>cyan</c>, <c>indigo</c>, <c>fuchsia</c>, <c>lime</c>.
    /// Unknown values fall back to <c>amber</c>.
    /// </summary>
    [Parameter] public string? Accent { get; set; }

    /// <summary>Initial visual family. Defaults to the original Classic appearance.</summary>
    [Parameter] public ThemePreset Preset { get; set; } = ThemePreset.Classic;

    /// <summary>Initial mode. When omitted, the legacy Dark flag and the operating system seed the first paint.</summary>
    [Parameter] public ThemeMode? Mode { get; set; }

    /// <summary>Initial density before a user preference has been stored.</summary>
    [Parameter] public LayoutDensity Density { get; set; } = LayoutDensity.Comfortable;

    /// <summary>Start in dark mode. Default false.</summary>
    [Parameter] public bool Dark { get; set; }

    private static readonly string AccentList = string.Join(',', ThemeAccents.All);
    private string SafeAccent => ThemeAccents.Normalize(Accent ?? ThemePresetCatalog.Accent(Preset));
    private static readonly string PresetList = string.Join(',', Enum.GetValues<ThemePreset>().Select(ThemePresetCatalog.Key));
    private string InitialDensity => Density.ToString().ToLowerInvariant();
    private string InitialMode => Mode switch { ThemeMode.Light => "0", ThemeMode.Dark => "1", _ => "system" };

    private static readonly string AssemblyVersion =
        typeof(OmniTheme).Assembly.GetName().Version?.ToString() ?? "1.0.0.0";

    private string CssHref =>
        $"_content/Omni.Blazor/css/omni.css?v={AssemblyVersion}";
}
