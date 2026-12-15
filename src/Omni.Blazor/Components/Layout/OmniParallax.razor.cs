using System.Globalization;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniParallax
{
    private ElementReference _sceneRef;
    private string _mode = "native";   // server-side default → caminho CSS nativo já vale no prerender
    private bool _disposed;
    private bool _creating;
    private bool _needsJs;
    private bool _native = true;
    private IAsyncDisposable? _handle;
    private BreakpointSubscription? _bpSub;

    /// <summary>Eixo da translação das camadas (cascata; a camada pode sobrescrever). Default Vertical.</summary>
    [Parameter] public ParallaxAxis Axis { get; set; } = ParallaxAxis.Vertical;

    /// <summary>Habilita parallax por ponteiro do mouse (desktop fine-pointer). Default false.</summary>
    [Parameter] public bool MouseParallax { get; set; }

    /// <summary>Intensidade do parallax de mouse (px ≈ 24 × valor por camada na velocidade 1). Default 1.</summary>
    [Parameter] public double MouseStrength { get; set; } = 1;

    /// <summary>Desliga o parallax (camadas em repouso). Default false.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>Desliga em telas pequenas (mobile sofre com jank/CLS de barra de endereço). Default true.</summary>
    [Parameter] public bool DisableOnMobile { get; set; } = true;

    /// <summary>Breakpoint até o qual (inclusive) o parallax fica desligado quando <see cref="DisableOnMobile"/>. Default Sm.</summary>
    [Parameter] public Breakpoint DisableBelow { get; set; } = Breakpoint.Sm;

    private string RootCss => CssBuilder.Default("omni-parallax")
        .AddClass(Class)
        .Build();

    private string RootStyle
    {
        get
        {
            var parts = new List<string>(2);
            if (MouseParallax)
                parts.Add($"--omni-px-mr: {(MouseStrength * 24).ToString(CultureInfo.InvariantCulture)}");
            if (!string.IsNullOrWhiteSpace(Style)) parts.Add(Style!);
            return parts.Count == 0 ? "" : string.Join("; ", parts);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _disposed) return;
        Element = _sceneRef;
        _native = await Px.SupportsNativeAsync();
        if (_disposed) return;
        await ApplyModeAsync();
        if (_disposed) return;
        _bpSub = Breakpoints.Register(_ => ApplyModeAsync());
        await _bpSub.InitializeAsync();
    }

    private async Task ApplyModeAsync()
    {
        var off = Disabled || (DisableOnMobile && Breakpoints.Current.AtMost(DisableBelow));
        var mode = off ? "off" : (_native ? "native" : "js");
        _needsJs = !off && (!_native || MouseParallax);

        if (mode != _mode)
        {
            _mode = mode;
            await InvokeAsync(StateHasChanged);
        }

        if (_disposed) return;
        if (_needsJs && _handle is null && !_creating)
        {
            _creating = true;
            try
            {
                var handle = await Px.CreateAsync(_sceneRef, new ParallaxOptions(_native, MouseParallax));
                if (!_disposed && _needsJs) _handle = handle;
                else if (handle is not null) await handle.DisposeAsync();
            }
            finally
            {
                _creating = false;
            }
        }
        else if (!_needsJs && _handle is not null)
        {
            var h = _handle;
            _handle = null;
            try { await h.DisposeAsync(); } catch { }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        if (_bpSub is not null) await _bpSub.DisposeAsync();
        if (_handle is not null) await _handle.DisposeAsync();
        _bpSub = null;
        _handle = null;
    }
}
