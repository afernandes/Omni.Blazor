using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniDrawer
{
    /// <summary>Layout pai (auto-cascateado). Usado para auto-registro.</summary>
    [CascadingParameter] public OmniLayout? Layout { get; set; }

    /// <summary>Ancoragem do drawer no layout. Default Left.</summary>
    [Parameter] public DrawerAnchor Anchor { get; set; } = DrawerAnchor.Left;

    /// <summary>Variante de comportamento. Default Responsive.</summary>
    [Parameter] public DrawerVariant Variant { get; set; } = DrawerVariant.Responsive;

    /// <summary>Breakpoint a partir do qual o Responsive vira overlay. Default Md (~1024px).</summary>
    [Parameter] public Breakpoint Breakpoint { get; set; } = Breakpoint.Md;

    /// <summary>Largura quando aberto. Default usa CSS var <c>--omni-drawer-w</c> (232px).</summary>
    [Parameter] public string? Width { get; set; }

    /// <summary>Largura quando em modo Mini (icon-only). Default usa <c>--omni-drawer-w-mini</c> (72px).</summary>
    [Parameter] public string? MiniWidth { get; set; }

    /// <summary>Estado aberto/fechado. Two-way binding com <c>@bind-Open</c>.
    /// Persistent: ignora (sempre visível); demais variantes: alterna visibilidade.</summary>
    [Parameter] public bool Open { get; set; } = true;

    /// <summary>Notifica mudança do estado <see cref="Open"/>.</summary>
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>Força modo collapsed (icon-only) independente da variante. Útil para Mini estático.</summary>
    [Parameter] public bool? Collapsed { get; set; }

    /// <summary>Se true (default), o drawer fecha automaticamente em modo
    /// overlay quando o usuário navega para outra rota. Útil em mobile —
    /// elimina boilerplate no AppShell consumidor.</summary>
    [Parameter] public bool AutoCloseOnNavigate { get; set; } = true;

    /// <summary>Quando true, o drawer Mini expande on-hover (ficando full-width)
    /// e retorna ao icon-only quando o mouse sai. Útil para combinar
    /// densidade visual com acesso rápido aos labels. Default false.</summary>
    [Parameter] public bool ExpandOnHover { get; set; }

    /// <summary>Slot opcional renderizado no topo do drawer — antes do
    /// ChildContent. Útil para logo do app, info do usuário, busca rápida.
    /// Inspirado em <c>MudDrawerHeader</c>.</summary>
    [Parameter] public RenderFragment? Header { get; set; }

    /// <summary>Slot opcional renderizado no rodapé do drawer — após o
    /// ChildContent. Útil para card de plano/upgrade, link de logout,
    /// versão do app. Padrão Slack/Discord/shadcn.</summary>
    [Parameter] public RenderFragment? Footer { get; set; }

    /// <summary>Quando true, persiste o estado <see cref="Open"/> em
    /// localStorage (chave <c>omni.drawer.{Id}</c> ou <see cref="PersistKey"/>).
    /// Sobrevive a F5 e navegação. Default false. Padrão shadcn/ui.</summary>
    [Parameter] public bool Persist { get; set; }

    /// <summary>Chave custom para persistência. Útil quando há múltiplos
    /// drawers e o Id auto-gerado mudaria entre sessões. Default null —
    /// usa o <see cref="OmniComponent.Id"/>.</summary>
    [Parameter] public string? PersistKey { get; set; }

    /// <summary>Enable desktop resizing with pointer, arrows, Home and End.</summary>
    [Parameter] public bool Resizable { get; set; }

    /// <summary>Minimum resize width in CSS pixels.</summary>
    [Parameter] public int MinWidthPx { get; set; } = 180;

    /// <summary>Maximum resize width in CSS pixels.</summary>
    [Parameter] public int MaxWidthPx { get; set; } = 520;

    /// <summary>Optional stable storage key for desktop width, independent of open state.</summary>
    [Parameter] public string? WidthPersistKey { get; set; }

    /// <summary>Committed desktop width in CSS pixels, suitable for binding Width.</summary>
    [Parameter] public EventCallback<string> WidthChanged { get; set; }

    private bool CanResize => Resizable && IsOpen && !IsCollapsed && !IsOverlayMode;
    private int Minimum => Math.Max(1, MinWidthPx);
    private int Maximum => Math.Max(Minimum, MaxWidthPx);
    private string? WidthKey => Resizable && !string.IsNullOrWhiteSpace(WidthPersistKey)
        ? $"omni.drawer.width.{WidthPersistKey}" : null;
    private ElementReference _aside;
    private ElementReference _grip;
    private bool _gripAttached;
    private int? _pixels;
    private string? _widthKey;
    private int _widthRevision;
    private bool _jsRegistered;
    private bool _registeredLayout;
    private bool _isMobileViewport;          // abaixo do Breakpoint, p/ Responsive
    private bool _navHooked;
    private string? _loadedKey;
    private int _preferenceRevision;
    private DotNetObjectReference<OmniDrawer>? _selfRef;
    private bool _disposed;
    private BreakpointSubscription? _bpSub;
    // Body lock + focus trap + Esc handler centralizados em OverlayLifecycle —
    // mesmo helper que OmniOverlay/Dialog/SplitView usam. Mantém só o estado
    // "ativo" via _overlay.IsActive, sem flag duplicada.
    private Omni.Blazor.Services.OverlayLifecycle? _overlay;

    private string PersistStorageKey => $"omni.drawer.{PersistKey ?? Id}";

    /// <summary>True quando o drawer está em modo icon-only (Mini sempre, ou Persistent forçado).</summary>
    public bool IsCollapsed => Collapsed
        ?? (Variant == DrawerVariant.Mini && !Open);

    /// <summary>True quando o drawer está visível no momento.</summary>
    public bool IsOpen => Variant switch
    {
        DrawerVariant.Persistent => true,
        DrawerVariant.Mini => true,
        DrawerVariant.Temporary => Open,
        DrawerVariant.Responsive => Open,
        _ => Open,
    };

    /// <summary>True quando o drawer flutua sobre o conteúdo (Temporary, ou Responsive em mobile).</summary>
    public bool IsOverlayMode => Variant == DrawerVariant.Temporary
        || (Variant == DrawerVariant.Responsive && _isMobileViewport);

    /// <summary>Indica se a viewport atual está abaixo do <see cref="Breakpoint"/>.</summary>
    public bool IsMobile => _isMobileViewport;

    private string AnchorAttr => Anchor == DrawerAnchor.Right ? "right" : "left";
    private string VariantAttr => Variant.ToString().ToLowerInvariant();

    private string RootCss => CssBuilder.Default("omni-sidebar")
        .AddClass("omni-drawer")
        .AddClass("omni-sidebar-collapsed omni-drawer-collapsed", IsCollapsed)
        .AddClass(Class)
        .Build();

    private string RootStyle
    {
        get
        {
            var parts = new List<string>(3);
            var width = CanResize && _pixels.HasValue ? $"{Math.Clamp(_pixels.Value, Minimum, Maximum)}px" : Width;
            if (!string.IsNullOrWhiteSpace(width)) parts.Add($"--omni-drawer-w: {width}");
            if (!string.IsNullOrWhiteSpace(MiniWidth)) parts.Add($"--omni-drawer-w-mini: {MiniWidth}");
            if (!string.IsNullOrWhiteSpace(Style)) parts.Add(Style!);
            return string.Join("; ", parts);
        }
    }

    protected override void OnInitialized()
    {
        RegisterParameter<string?>(nameof(Width))
            .WithParameter(() => Width)
            .WithChangeHandler(_ =>
            {
                _pixels = null;
                _widthRevision++;
            })
            .Attach();
        // Auto-registra no Layout para que DrawerToggle em outros slots
        // (AppBar) consiga encontrar este drawer via cascade do layout.
        if (Layout is not null && !_registeredLayout)
        {
            Layout.RegisterDrawer(this);
            _registeredLayout = true;
        }

        RegisterParameter<(DrawerVariant, Breakpoint, bool)>(nameof(Variant))
            .WithParameter(() => (Variant, Breakpoint, AutoCloseOnNavigate))
            .WithChangeHandler(_ => UpdateSubscriptionsAsync())
            .Attach();
    }

    private async Task UpdateSubscriptionsAsync()
    {
        if (_disposed) return;
        var watchNavigation = AutoCloseOnNavigate && Variant is DrawerVariant.Temporary or DrawerVariant.Responsive;
        if (watchNavigation != _navHooked)
        {
            if (watchNavigation) Nav.LocationChanged += OnLocationChanged;
            else Nav.LocationChanged -= OnLocationChanged;
            _navHooked = watchNavigation;
        }

        if (Variant != DrawerVariant.Responsive)
        {
            var previous = _bpSub;
            _bpSub = null;
            _isMobileViewport = false;
            if (previous is not null) await previous.DisposeAsync();
        }
        else if (_bpSub is null)
        {
            _bpSub = Breakpoints.Register(ApplyBreakpointAsync);
            await _bpSub.InitializeAsync();
        }
        else
        {
            await ApplyBreakpointAsync(Breakpoints.Current);
        }
    }

    private async Task ApplyBreakpointAsync(Breakpoint value)
    {
        if (_disposed || Variant != DrawerVariant.Responsive) return;
        var mobile = value < Breakpoint;
        if (_isMobileViewport == mobile) return;
        _isMobileViewport = mobile;
        _preferenceRevision++;
        if (Open == mobile)
        {
            Open = !mobile;
            await OpenChanged.InvokeAsync(Open);
        }
        if (!_disposed) StateHasChanged();
    }

    private async Task SyncWidthAsync()
    {
        if (!CanResize && _gripAttached)
        {
            _gripAttached = false;
            await NavigationJS.InvokeVoidAsync("detachDrawerGrip", _aside);
        }
        if (_widthKey != WidthKey)
        {
            await RestoreWidthAsync();
            if (_disposed) return;
        }
        if (CanResize && !_gripAttached)
        {
            _gripAttached = true;
            _selfRef ??= DotNetObjectReference.Create(this);
            await NavigationJS.InvokeVoidAsync("attachDrawerGrip", _grip, _selfRef);
        }
    }

    private async Task RestoreWidthAsync()
    {
        _widthKey = WidthKey;
        var revision = ++_widthRevision;
        _pixels = null;
        if (_widthKey is not null)
        {
            try
            {
                var saved = await CoreJS.InvokeAsync<string?>("storageGet", _widthKey);
                if (_disposed || revision != _widthRevision || _widthKey != WidthKey) return;
                if (int.TryParse(saved, out var width)) _pixels = Math.Clamp(width, Minimum, Maximum);
            }
            catch (JSException) { }
        }
        if (!_disposed) StateHasChanged();
    }

    /// <summary>Commit one desktop resize gesture. Pointer previews remain local to the browser.</summary>
    [JSInvokable]
    public async Task ResizeWidthAsync(int width)
    {
        if (_disposed || !CanResize) return;
        var pixels = Math.Clamp(width, Minimum, Maximum);
        var revision = ++_widthRevision;
        _pixels = pixels;
        StateHasChanged();
        if (WidthKey is string key)
        {
            try { await CoreJS.InvokeVoidAsync("storageSet", key, pixels.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
            catch (JSException) { }
        }
        if (!_disposed && revision == _widthRevision) await WidthChanged.InvokeAsync($"{pixels}px");
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_disposed && (Resizable || _gripAttached || _widthKey is not null)) await SyncWidthAsync();
        if (_disposed) return;
        if (firstRender && !_jsRegistered)
        {
            try
            {
                await OverlayJS.InvokeVoidAsync("registerPanelMenuFlyout", Id, "#" + Id);
                _jsRegistered = true;
                if (_disposed) await UnregisterFlyoutAsync();
            }
            catch { /* SSR / disconnected — JS will reregister on next render */ }
        }

        if (_disposed) return;

        // A profile can change without recreating the layout. Only the current
        // key may restore state, and explicit actions supersede a pending read.
        var key = Persist ? PersistStorageKey : null;
        if (key != _loadedKey)
        {
            _loadedKey = key;
            var revision = ++_preferenceRevision;
            if (key is not null)
            {
                var initial = Open;
                string? saved = null;
                try
                {
                    saved = await CoreJS.InvokeAsync<string?>("storageGet", key);
                }
                catch (JSException) { }
                catch (JSDisconnectedException) { }
                catch (OperationCanceledException) { }

                if (_disposed || revision != _preferenceRevision) return;
                if (Open == initial && saved is "0" or "1" or "true" or "false")
                {
                    var restored = saved is "1" or "true";
                    if (restored != Open)
                    {
                        Open = restored;
                        await OpenChanged.InvokeAsync(restored);
                        if (!_disposed) StateHasChanged();
                    }
                }
            }
        }

        if (_disposed) return;

        // Sync overlay-active state: when the drawer becomes an open overlay,
        // engage body lock + focus trap + Esc handler. When it closes (or
        // returns to in-grid mode), release them. OverlayLifecycle helper centraliza
        // a lógica de lock/unlock+setupOverlay/teardownOverlay reusada por
        // OmniOverlay/Dialog/SplitView.
        _overlay ??= new Omni.Blazor.Services.OverlayLifecycle(OverlayJS, Scroll, Id);
        var shouldBeActive = IsOverlayMode && IsOpen;
        if (shouldBeActive && !_overlay.IsActive)
        {
            _selfRef ??= DotNetObjectReference.Create(this);
            await _overlay.ActivateAsync(_selfRef);
        }
        else if (!shouldBeActive && _overlay.IsActive)
        {
            await _overlay.DeactivateAsync();
        }
    }

    /// <summary>Invoked by JS when Esc is pressed while this overlay is active.</summary>
    [JSInvokable]
    public Task OnEscape() => CloseAsync();

    /// <summary>Auto-close handler — fires when the URL changes while drawer is
    /// open in overlay mode. Prevents stale overlays when the user clicks a
    /// menu item that navigates.</summary>
    private void OnLocationChanged(object? _, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        if (!_disposed && AutoCloseOnNavigate && IsOverlayMode && Open)
        {
            ObserveTask(InvokeAsync(CloseAsync), "OmniDrawer.CloseOnNavigation");
        }
    }

    /// <summary>Abre o drawer programaticamente.</summary>
    public async Task OpenAsync()
    {
        if (_disposed || Open) return;
        var revision = ++_preferenceRevision;
        Open = true;
        if (OpenChanged.HasDelegate) await OpenChanged.InvokeAsync(true);
        if (_disposed || revision != _preferenceRevision) return;
        await SavePersistedStateAsync();
        if (!_disposed) StateHasChanged();
    }

    /// <summary>Fecha o drawer programaticamente.</summary>
    public async Task CloseAsync()
    {
        if (_disposed || !Open) return;
        var revision = ++_preferenceRevision;
        Open = false;
        if (OpenChanged.HasDelegate) await OpenChanged.InvokeAsync(false);
        if (_disposed || revision != _preferenceRevision) return;
        await SavePersistedStateAsync();
        if (!_disposed) StateHasChanged();
    }

    private async Task SavePersistedStateAsync()
    {
        if (!Persist || _loadedKey != PersistStorageKey) return;
        try { await CoreJS.InvokeVoidAsync("storageSet", PersistStorageKey, Open ? "1" : "0"); }
        catch { /* storage blocked */ }
    }

    /// <summary>Alterna o estado aberto/fechado. Usado pelo <c>OmniDrawerToggle</c>.</summary>
    public Task ToggleAsync() => Open ? CloseAsync() : OpenAsync();

    private async ValueTask UnregisterFlyoutAsync()
    {
        if (!_jsRegistered) return;
        _jsRegistered = false;
        try { await OverlayJS.InvokeVoidAsync("unregisterPanelMenuFlyout", Id); }
        catch (JSDisconnectedException) { }
        catch (JSException) { }
        catch (InvalidOperationException) { }
        catch (OperationCanceledException) { }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        if (_gripAttached)
        {
            try { await NavigationJS.InvokeVoidAsync("detachDrawerGrip", _aside); }
            catch (JSException) { }
            catch (ObjectDisposedException) { }
        }
        if (_navHooked)
        {
            Nav.LocationChanged -= OnLocationChanged;
            _navHooked = false;
        }
        if (_bpSub is not null) await _bpSub.DisposeAsync();
        if (_overlay is not null) await _overlay.DisposeAsync();
        if (_registeredLayout)
        {
            Layout?.UnregisterDrawer(this);
            _registeredLayout = false;
        }
        await UnregisterFlyoutAsync();
        _selfRef?.Dispose();
        _selfRef = null;
    }
}
