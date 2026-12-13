namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class ThemePickerPage
{
    protected override void OnInitialized() => Theme.OnChange += OnThemeChange;

    private void OnThemeChange() => _ = RefreshAsync();

    private async Task RefreshAsync()
    {
        try
        {
            await InvokeAsync(StateHasChanged);
        }
        catch (Exception exception)
        {
            await DispatchExceptionAsync(exception);
        }
    }

    public void Dispose() => Theme.OnChange -= OnThemeChange;
}
