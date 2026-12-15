using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Interactions;

public partial class App
{
    [Inject] private IServiceProvider Services { get; set; } = default!;
    private RecoveryTrial? Trial => Services.GetService<RecoveryTrial>();
}
