using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniBreakpointProvider
{
    /// <summary>Current breakpoint, cascaded to descendants. Two-way bindable via <c>@bind-Breakpoint</c>; updated on every viewport change. Default Md.</summary>
    [Parameter] public Breakpoint Breakpoint { get; set; }

    /// <summary>Fires whenever the active breakpoint changes. Enables <c>@bind-Breakpoint</c>.</summary>
    [Parameter] public EventCallback<Breakpoint> BreakpointChanged { get; set; }

    private Breakpoint _current = Breakpoint.Md;
    private BreakpointSubscription? _subscription;

    protected override async Task OnInitializedAsync()
    {
        _subscription = Breakpoints.Register(OnChanged);
        await _subscription.InitializeAsync();
    }

    private async Task OnChanged(Breakpoint bp)
    {
        if (bp == _current) return;
        _current = bp;
        Breakpoint = bp;
        if (BreakpointChanged.HasDelegate) await BreakpointChanged.InvokeAsync(bp);
        if (_subscription is not null) await InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
        var subscription = _subscription;
        _subscription = null;
        if (subscription is not null) await subscription.DisposeAsync();
    }
}
