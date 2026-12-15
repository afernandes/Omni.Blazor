namespace Omni.Blazor.Tests.Services;

/// <summary>
/// Behaviour of <see cref="ThemeService"/> under bUnit Loose mode. JS calls are
/// no-ops that return default(T), so the assertions target observable C# state
/// (Accent/Dark/Density/IsInitialized/IsUserPicked), the OnChange event, the
/// UseSystem revert path, and the exact JS invocations for the DOM attribute
/// writes and localStorage persistence (verified by name via VerifyInvoke).
/// </summary>
public class ThemeServiceTests : TestContextBase
{
    private ThemeService NewService() => new(
        new TestJsModule(JSInterop.JSRuntime),
        new TestJsModule(JSInterop.JSRuntime));

    [Fact]
    public void Defaults_are_amber_light_comfortable_and_not_initialized()
    {
        var svc = NewService();
        Assert.Equal("amber", svc.Accent);
        Assert.False(svc.Dark);
        Assert.Equal(LayoutDensity.Comfortable, svc.Density);
        Assert.False(svc.IsInitialized);
        Assert.False(svc.IsUserPicked);
    }

    [Fact]
    public async Task InitializeAsync_with_empty_storage_marks_initialized_and_not_user_picked()
    {
        // Loose mode: storageGet returns null -> the "empty storage" branch runs,
        // adopting whatever the DOM has (also null) and subscribing to the OS.
        var svc = NewService();
        var changes = 0;
        svc.OnChange += () => changes++;

        await svc.InitializeAsync();

        Assert.True(svc.IsInitialized);
        Assert.False(svc.IsUserPicked);
        Assert.Equal("amber", svc.Accent); // unchanged (DOM getAttr was null)
        Assert.False(svc.Dark);
        Assert.Equal(1, changes); // OnChange fires once from the finally block
    }

    [Fact]
    public async Task InitializeAsync_without_head_bootstrap_adopts_the_os_preference()
    {
        // No saved pick and no data-accent/data-theme on <html> means the
        // OmniTheme bootstrap never ran (static index.html host). Reading the
        // DOM back would say "light" on a dark OS, so the service asks the OS.
        JSInterop.Setup<bool>("omniBlazor.prefersColorSchemeDark").SetResult(true);

        var svc = NewService();
        await svc.InitializeAsync();

        Assert.True(svc.Dark);
        Assert.False(svc.IsUserPicked); // still following the OS
        JSInterop.VerifyInvoke("omniBlazor.setAttr"); // data-theme written to <html>
    }

    [Fact]
    public async Task InitializeAsync_keeps_light_when_bootstrap_ran_and_os_is_light()
    {
        // The bootstrap always writes data-accent, even in light mode — that is
        // the signal that phase 1 ran, so the OS is not consulted again.
        JSInterop.Setup<string?>("omniBlazor.getAttr", "html", "data-accent").SetResult("emerald");
        JSInterop.Setup<bool>("omniBlazor.prefersColorSchemeDark").SetResult(true);

        var svc = NewService();
        await svc.InitializeAsync();

        Assert.Equal("emerald", svc.Accent);
        Assert.False(svc.Dark); // adopted the DOM (no data-theme), not the OS
    }

    [Fact]
    public async Task InitializeAsync_is_idempotent()
    {
        var svc = NewService();
        var changes = 0;
        svc.OnChange += () => changes++;

        await svc.InitializeAsync();
        await svc.InitializeAsync(); // second call is a no-op (IsInitialized guard)

        Assert.True(svc.IsInitialized);
        Assert.Equal(1, changes); // only the first call raised OnChange
    }

    [Fact]
    public async Task InitializeAsync_restores_saved_accent_dark_and_density()
    {
        // Seed the saved value so the "restore" branch parses accent|dark|density.
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.theme")
                 .SetResult("emerald|1|spacious");

        var svc = NewService();
        await svc.InitializeAsync();

        Assert.True(svc.IsInitialized);
        Assert.True(svc.IsUserPicked); // a non-empty saved value means the user picked
        Assert.Equal("emerald", svc.Accent);
        Assert.True(svc.Dark);
        Assert.Equal(LayoutDensity.Spacious, svc.Density);
    }

    [Fact]
    public async Task InitializeAsync_legacy_two_part_value_defaults_density_to_comfortable()
    {
        // Migration-safe: an old 2-part value has no density -> Comfortable default.
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.theme")
                 .SetResult("crimson|0");

        var svc = NewService();
        await svc.InitializeAsync();

        Assert.Equal("crimson", svc.Accent);
        Assert.False(svc.Dark);
        Assert.Equal(LayoutDensity.Comfortable, svc.Density);
    }

    [Fact]
    public async Task SetAccentAsync_updates_state_preserves_system_mode_and_fires_change()
    {
        var svc = NewService();
        var changes = 0;
        svc.OnChange += () => changes++;

        await svc.SetAccentAsync("violet");

        Assert.Equal("violet", svc.Accent);
        Assert.False(svc.IsUserPicked);
        Assert.Equal(1, changes);
        // The DOM write goes through setAttr; verify the invocation happened.
        JSInterop.VerifyInvoke("omniBlazor.setAttr");
    }

    [Fact]
    public async Task SetDarkAsync_updates_state_and_persists()
    {
        var svc = NewService();
        var changes = 0;
        svc.OnChange += () => changes++;

        await svc.SetDarkAsync(true);

        Assert.True(svc.Dark);
        Assert.True(svc.IsUserPicked);
        Assert.Equal(1, changes);
        JSInterop.VerifyInvoke("omniBlazor.storageSet"); // PersistAsync ran
    }

    [Fact]
    public async Task ToggleDarkAsync_flips_dark_each_call()
    {
        var svc = NewService();

        await svc.ToggleDarkAsync();
        Assert.True(svc.Dark);

        await svc.ToggleDarkAsync();
        Assert.False(svc.Dark);
    }

    [Fact]
    public async Task SetDensityAsync_updates_density_preserves_system_mode_and_fires_change()
    {
        var svc = NewService();
        var changes = 0;
        svc.OnChange += () => changes++;

        await svc.SetDensityAsync(LayoutDensity.Compact);

        Assert.Equal(LayoutDensity.Compact, svc.Density);
        Assert.False(svc.IsUserPicked);
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task UseSystemColorSchemeAsync_clears_user_picked_and_fires_change()
    {
        var svc = NewService();
        await svc.SetDarkAsync(false); // user-picks light first
        Assert.True(svc.IsUserPicked);

        // Drive the OS preference to dark so we verify the service ADOPTS it, rather than
        // relying on Loose mode's default false.
        JSInterop.Setup<bool>("omniBlazor.prefersColorSchemeDark").SetResult(true);

        var changesAfter = 0;
        svc.OnChange += () => changesAfter++;

        await svc.UseSystemColorSchemeAsync();

        Assert.False(svc.IsUserPicked); // reverted to following the OS
        Assert.True(svc.Dark);          // adopted the OS preference (dark)
        Assert.Equal(1, changesAfter);
        JSInterop.VerifyInvoke("omniBlazor.storageSet", 2);
    }

    [Fact]
    public async Task OnColorSchemeChanged_is_ignored_after_user_picked()
    {
        var svc = NewService();
        await svc.SetDarkAsync(false); // user picked light
        Assert.True(svc.IsUserPicked);

        var changes = 0;
        svc.OnChange += () => changes++;

        // OS reports dark, but the user's explicit pick wins -> no-op.
        await svc.OnColorSchemeChanged(true);

        Assert.False(svc.Dark);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task OnColorSchemeChanged_applies_os_value_when_following_system()
    {
        var svc = NewService();
        await svc.InitializeAsync(); // empty storage -> following the OS (not user-picked)
        Assert.False(svc.IsUserPicked);

        var changes = 0;
        svc.OnChange += () => changes++;

        await svc.OnColorSchemeChanged(true); // OS switched to dark

        Assert.True(svc.Dark);
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task OnColorSchemeChanged_no_change_when_value_matches_current()
    {
        var svc = NewService(); // Dark is already false, not user-picked
        var changes = 0;
        svc.OnChange += () => changes++;

        await svc.OnColorSchemeChanged(false); // same as current -> guarded no-op

        Assert.False(svc.Dark);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task DisposeAsync_is_idempotent_and_stops_further_change_from_os()
    {
        var svc = NewService();
        await svc.InitializeAsync(); // following the OS

        await svc.DisposeAsync();
        await svc.DisposeAsync(); // second dispose is a no-op guard

        var changes = 0;
        svc.OnChange += () => changes++;

        // After dispose, the OS handler bails out (_disposed guard).
        await svc.OnColorSchemeChanged(true);

        Assert.False(svc.Dark);
        Assert.Equal(0, changes);
    }

    [Theory]
    [InlineData("blue|true|compact", true, "blue", LayoutDensity.Compact)]
    [InlineData("blue|FALSE|spacious", false, "blue", LayoutDensity.Spacious)]
    [InlineData("unknown|1|100", true, "amber", LayoutDensity.Comfortable)]
    public async Task InitializeAsync_LegacyPreference_NormalizesValues(string value, bool dark, string accent, LayoutDensity density)
    {
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.theme").SetResult(value);
        await using var service = NewService();
        await service.InitializeAsync();
        Assert.Equal(dark, service.Dark);
        Assert.Equal(accent, service.Accent);
        Assert.Equal(density, service.Density);
    }

    [Fact]
    public async Task UseSystemColorSchemeAsync_AfterCustomization_PreservesIndependentPreferences()
    {
        await using var service = NewService();
        await service.InitializeAsync();
        await service.SetAccentAsync("blue");
        await service.SetDensityAsync(LayoutDensity.Compact);
        await service.OnColorSchemeChanged(true);
        Assert.True(service.Dark);
        await service.SetDarkAsync(false);
        await service.UseSystemColorSchemeAsync();
        Assert.Equal(ThemeMode.System, service.Mode);
        Assert.Equal("blue|system|compact|classic", JSInterop.Invocations["omniBlazor.storageSet"].Last().Arguments.Last());
    }

    [Fact]
    public async Task InitializeAsync_SeededAppearance_AdoptsModeAndDensity()
    {
        JSInterop.Setup<string?>("omniBlazor.getAttr", "html", "data-theme-mode").SetResult("light");
        JSInterop.Setup<string?>("omniBlazor.getAttr", "html", "data-accent").SetResult("blue");
        JSInterop.Setup<string?>("omniBlazor.getAttr", "html", "data-density").SetResult("compact");
        await using var service = NewService();
        await service.InitializeAsync();
        await service.OnColorSchemeChanged(true);
        Assert.Equal(ThemeMode.Light, service.Mode);
        Assert.False(service.Dark);
        await service.SetPresetAsync(ThemePreset.Classic);
        Assert.Equal(LayoutDensity.Compact, service.Density);
        Assert.Equal("amber", service.Accent);
        await service.SetModeAsync(ThemeMode.Dark);
        Assert.True(service.Dark);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SetPresetAsync((ThemePreset)999));
        Assert.Equal(ThemePreset.Classic, service.Preset);
    }

    [Theory]
    [InlineData(ThemePreset.Grafite, "indigo", "grafite")]
    [InlineData(ThemePreset.Farol, "blue", "farol")]
    [InlineData(ThemePreset.Jade, "emerald", "jade")]
    [InlineData(ThemePreset.Metronic, "blue", "metronic")]
    [InlineData(ThemePreset.Oceano, "blue", "oceano")]
    [InlineData(ThemePreset.Ambar, "amber", "ambar")]
    public async Task SetPresetAsync_SwitchThenReload_PreservesModeDensityAndIndependentAccent(
        ThemePreset preset, string accent, string key)
    {
        await using var service = NewService();
        await service.SetModeAsync(ThemeMode.Dark);
        await service.SetDensityAsync(LayoutDensity.Spacious);
        await service.SetPresetAsync(preset);
        Assert.Equal(accent, service.Accent);
        await service.SetAccentAsync("teal");
        var saved = Assert.IsType<string>(JSInterop.Invocations["omniBlazor.storageSet"].Last().Arguments.Last());
        Assert.Equal($"teal|1|spacious|{key}", saved);
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.theme").SetResult(saved);
        await using var restored = NewService();
        await restored.InitializeAsync();
        Assert.Equal(preset, restored.Preset);
        Assert.Equal("teal", restored.Accent);
        Assert.Equal(ThemeMode.Dark, restored.Mode);
        Assert.Equal(LayoutDensity.Spacious, restored.Density);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UseSystemColorSchemeAsync_DelayedRead_DoesNotOverwriteNewerMode(bool manual)
    {
        var read = JSInterop.Setup<bool>("omniBlazor.prefersColorSchemeDark");
        await using var service = NewService();
        var applying = service.UseSystemColorSchemeAsync();
        JSInterop.VerifyInvoke("omniBlazor.subscribeColorScheme");
        if (manual) await service.SetDarkAsync(true);
        else await service.OnColorSchemeChanged(true);
        read.SetResult(false);
        await applying;
        Assert.True(service.Dark);
        Assert.Equal(manual ? ThemeMode.Dark : ThemeMode.System, service.Mode);
    }

    [Fact]
    public async Task SetPresetAsync_WhileRestoringPreferences_KeepsLatestChoice()
    {
        var read = JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.theme");
        await using var service = NewService();
        var startup = service.InitializeAsync();
        Assert.Same(startup, service.InitializeAsync());
        var select = service.SetPresetAsync(ThemePreset.Oceano);
        read.SetResult("amber|1|compact|classic");
        await Task.WhenAll(startup, select);
        Assert.Equal(ThemePreset.Oceano, service.Preset);
        Assert.Equal("blue", service.Accent);
        Assert.Equal(ThemeMode.Dark, service.Mode);
        Assert.Equal(LayoutDensity.Compact, service.Density);
        Assert.Equal("blue|1|compact|oceano", JSInterop.Invocations["omniBlazor.storageSet"].Last().Arguments.Last());
    }
}
