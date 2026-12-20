using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class ForecastEditor
{
    [Parameter] public string? Initial { get; set; }

    public string? Draft { get; private set; }

    protected override void OnInitialized() => Draft = Initial;
}
