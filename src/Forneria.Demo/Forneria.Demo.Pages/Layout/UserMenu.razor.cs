using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Components;

namespace Forneria.Demo.Pages.Layout;

public partial class UserMenu
{
    private OmniButton? _trigger;

    private async Task HandleKeyAsync(KeyboardEventArgs args)
    {
        if (_open && args.Key == "Escape")
        {
            Close();
            if (_trigger is not null)
                await _trigger.Element.FocusAsync(preventScroll: true);
        }
    }

    private bool _open;
    private string TriggerCss => "omni-hd-user-trigger" + (_open ? " is-open" : "");

    protected override void OnInitialized() => Theme.OnChange += OnThemeChanged;

    private void Toggle() => _open = !_open;
    private void Close() => _open = false;

    private void Pick(string action)
    {
        _open = false;
        Toast.Info("Menu do usuário", action);
    }

    private async Task SetTheme(bool dark)
    {
        if (Theme.Dark != dark) await Theme.SetDarkAsync(dark);
    }

    private void OnThemeChanged() => InvokeAsync(StateHasChanged);

    public void Dispose() => Theme.OnChange -= OnThemeChanged;
}
