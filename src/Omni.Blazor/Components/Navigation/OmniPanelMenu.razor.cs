using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniPanelMenu : IAsyncDisposable
{
    private ElementReference _menu;
    private bool _attached;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _attached = true;
        await NavigationJS.InvokeVoidAsync("attachPanelMenu", _menu);
    }

    public async ValueTask DisposeAsync()
    {
        if (!_attached) return;
        _attached = false;
        try
        {
            await NavigationJS.InvokeVoidAsync("detachPanelMenu", _menu);
        }
        catch (JSDisconnectedException) { }
        catch (ObjectDisposedException) { }
    }

    /// <summary>Optional section label rendered above the menu (e.g. "WORKSPACE").</summary>
    [Parameter] public string? SectionLabel { get; set; }

    private string RootCss => CssBuilder.Default("omni-panel-menu")
        .AddClass(Class)
        .Build();
}
