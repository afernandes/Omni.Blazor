using Microsoft.JSInterop;
using Omni.Blazor.Models;

namespace Omni.Blazor.Services;

/// <summary>Coordinates accent, density and light/dark preferences independently.</summary>
public class ThemeService : IAsyncDisposable
{
    private const string StorageKey = "omni.theme";

    private readonly IOmniCoreJsModule _coreJs;
    private readonly IOmniResponsiveJsModule _responsiveJs;
    private DotNetObjectReference<ThemeService>? _selfRef;
    private bool _colorSchemeSubscribed;
    private bool _userPicked;
    private bool _disposed;

    public ThemePreset Preset { get; private set; } = ThemePreset.Classic;
    public string Accent { get; private set; } = "amber";
    public bool Dark { get; private set; }
    public LayoutDensity Density { get; private set; } = LayoutDensity.Comfortable;
    public bool IsInitialized { get; private set; }

    public event Action? OnChange;

    internal ThemeService(IOmniCoreJsModule coreJs, IOmniResponsiveJsModule responsiveJs)
    {
        _coreJs = coreJs;
        _responsiveJs = responsiveJs;
    }

    /// <summary>
    /// Restore previously saved theme from localStorage and apply it. Safe to
    /// call multiple times — subsequent calls are no-ops once initialized.
    /// </summary>
    public async Task InitializeAsync()
    {
        if (IsInitialized) return;

        try
        {
            var saved = await _coreJs.InvokeAsync<string?>("storageGet", StorageKey);
            if (!string.IsNullOrEmpty(saved))
            {
                var parts = saved.Split('|');
                Accent = ThemeAccents.Normalize(parts[0]);
                var mode = parts.ElementAtOrDefault(1)?.ToLowerInvariant();
                _userPicked = mode is "1" or "0" or "true" or "false";
                Dark = _userPicked ? mode is "1" or "true" : await _responsiveJs.InvokeAsync<bool>("prefersColorSchemeDark");
                Density = ThemePresetCatalog.Density(parts.ElementAtOrDefault(2));
                Preset = ThemePresetCatalog.Parse(parts.ElementAtOrDefault(3) ??
                    await _coreJs.InvokeAsync<string?>("getAttr", "html", "data-preset"));
                await ApplyPresetAsync();
                await ApplyModeAsync();
                if (!_userPicked) await SubscribeColorSchemeAsync();
                await _coreJs.InvokeVoidAsync("setAttr", "html", "data-density",
                    Density == LayoutDensity.Comfortable ? null : Density.ToString().ToLowerInvariant());
            }
            else
            {
                _userPicked = false;
                // Adopt whatever the inline script already applied (localStorage
                // was empty, so the script used prefers-color-scheme). Reading
                // back from DOM keeps the service in sync with the initial paint.
                var domAccent = await _coreJs.InvokeAsync<string?>("getAttr", "html", "data-accent");
                var domTheme = await _coreJs.InvokeAsync<string?>("getAttr", "html", "data-theme");
                Preset = ThemePresetCatalog.Parse(await _coreJs.InvokeAsync<string?>("getAttr", "html", "data-preset"));
                Density = ThemePresetCatalog.Density(await _coreJs.InvokeAsync<string?>("getAttr", "html", "data-density"));
                var domMode = await _coreJs.InvokeAsync<string?>("getAttr", "html", "data-theme-mode");
                _userPicked = domMode is "light" or "dark";
                Accent = ThemeAccents.Normalize(domAccent ?? ThemePresetCatalog.Accent(Preset));
                Dark = domTheme == "dark";

                // Defensive: a host without the <head> bootstrap (a static
                // index.html in MAUI/Photino, or an App.razor missing
                // <OmniTheme />) paints with no data-accent/data-theme at all,
                // and reading the DOM back would report light on a dark OS.
                // No attribute means nobody seeded the theme, so ask the OS
                // and apply it — one round-trip, only on that path.
                if (string.IsNullOrEmpty(domAccent) && string.IsNullOrEmpty(domTheme))
                {
                    Dark = await _responsiveJs.InvokeAsync<bool>("prefersColorSchemeDark");
                    if (Dark) await _coreJs.InvokeVoidAsync("setAttr", "html", "data-theme", "dark");
                }

                // Subscribe to OS color-scheme changes so the app follows the
                // system theme until the user makes a manual choice (which will
                // unsubscribe below). The handler fires when the user toggles
                // dark/light in Settings while the app is running.
                if (!_userPicked) await SubscribeColorSchemeAsync();
            }
        }
        catch
        {
            // Prerender / no-JS scenarios — fall back silently to defaults.
        }
        finally
        {
            IsInitialized = true;
            OnChange?.Invoke();
        }
    }

    private async Task ApplyPresetAsync()
    {
        await _coreJs.InvokeVoidAsync("setAttr", "html", "data-preset", ThemePresetCatalog.Key(Preset));
        await _coreJs.InvokeVoidAsync("setAttr", "html", "data-accent", Accent);
    }

    private async Task ApplyModeAsync()
    {
        await _coreJs.InvokeVoidAsync("setAttr", "html", "data-theme-mode", Mode.ToString().ToLowerInvariant());
        await _coreJs.InvokeVoidAsync("setAttr", "html", "data-theme", Dark ? "dark" : null);
    }

    /// <summary>Selects a family and its default accent while preserving density and mode.</summary>
    public async Task SetPresetAsync(ThemePreset preset)
    {
        if (!Enum.IsDefined(preset)) throw new ArgumentOutOfRangeException(nameof(preset));
        Preset = preset;
        Accent = ThemePresetCatalog.Accent(preset);
        await ApplyPresetAsync();
        await PersistAsync();
        OnChange?.Invoke();
    }

    public Task SetModeAsync(ThemeMode mode) => mode switch
    {
        ThemeMode.System => UseSystemColorSchemeAsync(),
        ThemeMode.Light => SetDarkAsync(false),
        ThemeMode.Dark => SetDarkAsync(true),
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    public async Task SetAccentAsync(string accent)
    {
        Accent = ThemeAccents.Normalize(accent);
        await _coreJs.InvokeVoidAsync("setAttr", "html", "data-accent", Accent);
        await PersistAsync();
        OnChange?.Invoke();
    }

    public async Task SetDarkAsync(bool dark)
    {
        Dark = dark;
        _userPicked = true;
        await UnsubscribeColorSchemeAsync();
        await ApplyModeAsync();
        await PersistAsync();
        OnChange?.Invoke();
    }

    public async Task ToggleDarkAsync() => await SetDarkAsync(!Dark);

    /// <summary>Define a densidade global do layout (Compact, Comfortable,
    /// Spacious). Aplica <c>data-density</c> em <c>&lt;html&gt;</c> e
    /// persiste em localStorage. Comfortable é o default — não emite atributo
    /// (mantém os tokens base). Padrão Salesforce/Material design density.</summary>
    public async Task SetDensityAsync(LayoutDensity density)
    {
        if (!Enum.IsDefined(density)) throw new ArgumentOutOfRangeException(nameof(density));
        Density = density;
        var value = density == LayoutDensity.Comfortable ? null : density.ToString().ToLowerInvariant();
        try { await _coreJs.InvokeVoidAsync("setAttr", "html", "data-density", value); }
        catch { /* SSR */ }
        await PersistAsync();
        OnChange?.Invoke();
    }

    /// <summary>
    /// Stop following the user's explicit preference and revert to the OS's
    /// prefers-color-scheme. Preserves the accent and density and re-subscribes
    /// to the OS color-scheme observer. Useful for a "Reset to system default"
    /// option in a settings menu.
    /// </summary>
    public async Task UseSystemColorSchemeAsync()
    {
        try
        {
            _userPicked = false;
            await PersistAsync();
            // Read current OS preference and apply.
            var prefersDark = await _responsiveJs.InvokeAsync<bool>("prefersColorSchemeDark");
            Dark = prefersDark;
            await ApplyModeAsync();
            await SubscribeColorSchemeAsync();
            OnChange?.Invoke();
        }
        catch { /* SSR / no-JS */ }
    }

    /// <summary>Indicates whether the user explicitly picked a theme (true) or
    /// is following the OS's <c>prefers-color-scheme</c> (false).</summary>
    public bool IsUserPicked => _userPicked;
    public ThemeMode Mode => !_userPicked ? ThemeMode.System : Dark ? ThemeMode.Dark : ThemeMode.Light;

    /// <summary>Invoked by JS when the OS color-scheme changes. Only active
    /// while the user has NOT made an explicit pick.</summary>
    [JSInvokable]
    public async Task OnColorSchemeChanged(bool prefersDark)
    {
        if (_userPicked || _disposed) return;
        if (Dark == prefersDark) return;
        Dark = prefersDark;
        try { await _coreJs.InvokeVoidAsync("setAttr", "html", "data-theme", Dark ? "dark" : null); }
        catch { /* JS gone */ }
        OnChange?.Invoke();
    }

    private async Task SubscribeColorSchemeAsync()
    {
        if (_colorSchemeSubscribed || _disposed) return;
        _selfRef ??= DotNetObjectReference.Create(this);
        try
        {
            await _responsiveJs.InvokeAsync<bool>("subscribeColorScheme",
                "themeService", _selfRef, nameof(OnColorSchemeChanged));
            _colorSchemeSubscribed = true;
        }
        catch { /* SSR */ }
    }

    private async Task UnsubscribeColorSchemeAsync()
    {
        if (!_colorSchemeSubscribed) return;
        try { await _responsiveJs.InvokeVoidAsync("unsubscribeColorScheme", "themeService"); }
        catch { /* JS gone */ }
        _colorSchemeSubscribed = false;
    }

    private async Task PersistAsync()
    {
        try
        {
            // Format: accent|0/1/system|density|preset.
            // Migration-safe: leituras antigas (2 partes) caem no default
            // Density=Comfortable; gravações novas (3 partes) são lidas
            // corretamente pelo Parse no InitializeAsync.
            var value = $"{Accent}|{(_userPicked ? Dark ? "1" : "0" : "system")}|{Density.ToString().ToLowerInvariant()}|{ThemePresetCatalog.Key(Preset)}";
            await _coreJs.InvokeVoidAsync("storageSet", StorageKey, value);
        }
        catch
        {
            // Silently ignore in prerender / no-JS scenarios.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await UnsubscribeColorSchemeAsync();
        _selfRef?.Dispose();
        _selfRef = null;
    }
}
