using Microsoft.Extensions.DependencyInjection;

namespace Omni.Blazor.Tests.Components.Overlay;

public class CommandPaletteLifetimeTests : TestContextBase
{
    [Fact]
    public async Task DisposeAsync_HotkeyPending_IgnoresCallbackAndReleasesRegistration()
    {
        var pending = JSInterop.SetupVoid("omniBlazor.registerHotkey", _ => true);
        var changes = 0;
        var cut = Render<OmniCommandPalette>(p => p.Add(c => c.OpenChanged, _ => changes++));
        var hotkeys = Services.GetRequiredService<HotkeyService>();
        var id = Assert.IsType<string>(JSInterop.VerifyInvoke("omniBlazor.registerHotkey").Arguments[0]);
        await cut.Instance.DisposeAsync();
        await cut.InvokeAsync(() => hotkeys.OnHotkeyAsync(id, new()));
        pending.SetVoidResult();
        Assert.Equal(0, changes);
        cut.WaitForAssertion(() => Assert.Equal(0, hotkeys.RegistrationCount));
        Assert.Equal(id, JSInterop.VerifyInvoke("omniBlazor.unregisterHotkey").Arguments[0]);
    }

    [Fact]
    public async Task DisposeAsync_LateInput_DoesNotRestartSearch()
    {
        var searches = 0;
        var cut = Render<OmniCommandPalette>(p => p.Add(c => c.Open, true)
            .Add(c => c.SearchDebounce, 0)
            .Add(c => c.CommandSource, _ =>
            {
                searches++;
                return Task.FromResult(Enumerable.Empty<OmniCommand>());
            }));
        await cut.Instance.DisposeAsync();
        cut.Find(".omni-cmdk-input").Input("late");
        Assert.Equal(0, searches);
    }
}
