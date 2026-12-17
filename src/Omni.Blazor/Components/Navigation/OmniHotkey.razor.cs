using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniHotkey
{
    private int _registrationRevision;
    private bool _disposed;

    private async Task ReRegisterAsync(string? spec)
    {
        if (_disposed) return;
        var revision = ++_registrationRevision;
        var previous = _handle;
        _handle = null;
        if (previous is not null) await previous.DisposeAsync();
        if (revision != _registrationRevision || spec is null) return;

        var combos = HotkeyCombo.ParseMany(spec);
        if (combos.Length == 0) return;
        var handle = await Hotkeys.RegisterAsync(combos, OnPressedAsync, PreventDefault, StopPropagation);
        if (revision != _registrationRevision)
        {
            await handle.DisposeAsync();
            return;
        }

        _handle = handle;
        if (Disabled) await Hotkeys.SetDisabledAsync(handle, true);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        _registrationRevision++;
        var handle = _handle;
        _handle = null;
        if (handle is not null) await handle.DisposeAsync();
    }
}
