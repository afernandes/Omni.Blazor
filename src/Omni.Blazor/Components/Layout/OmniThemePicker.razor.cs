using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniThemePicker
{
    /// <summary>Cores de accent oferecidas. Por padrão, as 12 cores da biblioteca.</summary>
    [Parameter] public IReadOnlyList<string> Accents { get; set; } = ThemeAccents.All;

    /// <summary>Texto acessível do botão (aria-label / tooltip). Default "Tema".</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>Mostra a seção de densidade (Compacto/Padrão/Espaçoso) no
    /// dropdown. Default true. P3.3 — Layout density toggle.</summary>
    [Parameter] public bool ShowDensity { get; set; } = true;

    /// <summary>Show the built-in family selector. Defaults to true.</summary>
    [Parameter] public bool ShowPresets { get; set; } = true;

    /// <summary>Optional localized display name for each family. Storage keys remain stable.</summary>
    [Parameter] public Func<ThemePreset, string>? PresetText { get; set; }

    private string PresetLabel(ThemePreset preset) =>
        PresetText?.Invoke(preset) ?? (preset == ThemePreset.Ambar ? "Âmbar" : preset.ToString());

    private Task SelectPresetAsync(ChangeEventArgs args) =>
        Theme.SetPresetAsync(ThemePresetCatalog.Parse(args.Value as string));

    private bool _open;

    private string RootCss => CssBuilder.Default("omni-theme-picker-btn")
        .AddClass(Class)
        .Build();

    protected override void OnInitialized()
    {
        Theme.OnChange += OnThemeChange;
    }

    private void OnThemeChange() => InvokeAsync(StateHasChanged);

    private async Task SetAccent(string accent)
    {
        await Theme.SetAccentAsync(accent);
    }

    private async Task SetDark(bool dark)
    {
        await Theme.SetDarkAsync(dark);
    }

    private async Task UseSystem()
    {
        await Theme.UseSystemColorSchemeAsync();
    }

    private async Task SetDensity(LayoutDensity density)
    {
        await Theme.SetDensityAsync(density);
    }

    public void Dispose() => Theme.OnChange -= OnThemeChange;
}
