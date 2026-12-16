namespace Forneria.Demo.Pages.Layout;

public partial class AppShellPdv
{
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !Theme.IsInitialized)
        {
            try { await Theme.InitializeAsync(); StateHasChanged(); }
            catch { /* swallow */ }
        }
    }
}
