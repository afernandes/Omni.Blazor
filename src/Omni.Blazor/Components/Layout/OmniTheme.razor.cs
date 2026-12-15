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
    [Parameter] public string Accent { get; set; } = "amber";

    /// <summary>Start in dark mode. Default false.</summary>
    [Parameter] public bool Dark { get; set; }

    private static readonly string AccentList = string.Join(',', ThemeAccents.All);
    private string SafeAccent => ThemeAccents.Normalize(Accent);

    private static readonly string AssemblyVersion =
        typeof(OmniTheme).Assembly.GetName().Version?.ToString() ?? "1.0.0.0";

    private string CssHref =>
        $"_content/Omni.Blazor/css/omni.css?v={AssemblyVersion}";
}
