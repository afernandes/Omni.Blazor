using Microsoft.AspNetCore.Components;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniGridRefreshAlert
{
    private bool _resolved;

    /// <summary>Reload only the grid data after a confirmed write.</summary>
    [Parameter, EditorRequired] public Func<Task<bool>> Refresh { get; set; } = default!;

    /// <summary>Prevent retries while a conflicting operation is active.</summary>
    [Parameter] public bool Disabled { get; set; }

    private string RootCss => CssBuilder.Default("omni-alert omni-alert-danger omni-data-grid-form-error")
        .AddClass(Class).Build();

    private async Task RetryAsync() => _resolved = await Refresh();
}
