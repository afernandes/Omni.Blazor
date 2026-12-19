using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Interactions;

public partial class App
{
    [Inject] private IServiceProvider Services { get; set; } = default!;
    private bool Navigation => Services.GetService<NavigationProbe>() is not null;
    private bool Transport => Services.GetService<HttpTrial>() is not null;
    private RecoveryTrial? Trial => Services.GetService<RecoveryTrial>();
}
