using Omni.Blazor.Components;

namespace Forneria.Demo.Pages.Layout;

public partial class ShowcaseLayout
{
    private OmniTextBox? _searchBox;

    private void OnSearch(string? query)
    {
        _query = query ?? "";
        Recompute();
    }

    private async Task Clear()
    {
        OnSearch(null);
        if (_searchBox is not null)
            await _searchBox.FocusAsync();
    }
}
