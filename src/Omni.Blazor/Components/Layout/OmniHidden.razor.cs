using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniHidden
{
    /// <summary>Breakpoint que serve de pivô para a regra de visibilidade. Default Md.</summary>
    [Parameter] public Breakpoint Breakpoint { get; set; } = Breakpoint.Md;

    /// <summary>Modo de comparação: Down (default — esconde abaixo/igual ao breakpoint),
    /// Up (esconde acima/igual), Only (esconde apenas no breakpoint exato).</summary>
    [Parameter] public HiddenMode Mode { get; set; } = HiddenMode.Down;

    /// <summary>Inverte a lógica de visibilidade. Útil para renderizar SOMENTE
    /// quando a regra de hide seria true.</summary>
    [Parameter] public bool Invert { get; set; }

    private Breakpoint _current = Breakpoint.Md;
    private BreakpointSubscription? _subscription;

    /// <summary>True quando o ChildContent deve ser renderizado.</summary>
    public bool Visible
    {
        get
        {
            var hide = Mode switch
            {
                HiddenMode.Down => _current <= Breakpoint,
                HiddenMode.Up => _current >= Breakpoint,
                HiddenMode.Only => _current == Breakpoint,
                _ => false,
            };
            return Invert ? hide : !hide;
        }
    }

    protected override async Task OnInitializedAsync()
    {
        _subscription = Breakpoints.Register(bp =>
        {
            if (bp == _current) return;
            _current = bp;
            ObserveTask(InvokeAsync(StateHasChanged), "OmniHidden.Render");
        });
        await _subscription.InitializeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        var subscription = _subscription;
        _subscription = null;
        if (subscription is not null) await subscription.DisposeAsync();
    }
}
