using System.Diagnostics.CodeAnalysis;
using Microsoft.JSInterop;

namespace Omni.Blazor.Services;

/// <summary>
/// Encapsula o ciclo de vida "overlay ativo" compartilhado por
/// <c>OmniOverlay</c>, <c>OmniDrawer</c>, <c>OmniSplitView</c> e
/// <c>OmniDialogHost</c>: body scroll lock + JS interop pra setup/teardown
/// do overlay (focus trap + Esc handler + autofocus inteligente + stack-aware
/// key handling).
///
/// <para>Antes desse helper, cada um desses 4 componentes tinha ~30 linhas
/// idênticas de <c>Activate/DeactivateOverlayAsync</c>. Agora a lógica vive
/// num lugar só — bug fixes ficam em 1 ponto, comportamento não pode
/// driftear entre componentes.</para>
///
/// <para>Uso típico (em componente Blazor):</para>
/// <code>
/// private OverlayLifecycle? _overlay;
/// private DotNetObjectReference&lt;MyComponent&gt;? _selfRef;
///
/// protected override void OnInitialized()
/// {
///     _overlay = new OverlayLifecycle(JS, Scroll, Id);
/// }
///
/// private async Task OpenAsync()
/// {
///     // ... your open logic ...
///     _selfRef ??= DotNetObjectReference.Create(this);
///     await _overlay!.ActivateAsync(_selfRef);
/// }
///
/// private async Task CloseAsync()
/// {
///     // ... your close logic ...
///     await _overlay!.DeactivateAsync();
/// }
///
/// [JSInvokable]
/// public Task OnEscape() =&gt; CloseAsync();
///
/// public async ValueTask DisposeAsync()
/// {
///     if (_overlay is not null) await _overlay.DisposeAsync();
///     _selfRef?.Dispose();
/// }
/// </code>
///
/// <para>O que o helper NÃO faz (responsabilidade do componente):</para>
/// <list type="bullet">
///   <item>Gerenciar visibilidade (Open/Close state)</item>
///   <item>Renderizar backdrop / scrim — isso é CSS do componente</item>
///   <item>LocationChanged auto-close — só Drawer/SplitView fazem</item>
///   <item>BreakpointService subscription — específico de cada componente</item>
///   <item>Stack management de dialogs — responsabilidade do DialogService</item>
///   <item>Criar o DotNetObjectReference — componente cria, helper só usa</item>
/// </list>
/// </summary>
internal sealed class OverlayLifecycle : IAsyncDisposable
{
    private readonly IOmniOverlayJsModule _js;
    private readonly ScrollManager _scroll;
    private readonly string _id;
    private readonly string _selector;
    private readonly string _scrollTarget;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _isActive;
    private bool _ownsScroll;
    private bool _disposed;

    /// <summary>True quando o overlay está com scroll lock + JS handlers ativos.</summary>
    public bool IsActive => _isActive;

    /// <param name="js">JSRuntime injetado no componente.</param>
    /// <param name="scroll">ScrollManager injetado no componente (singleton).</param>
    /// <param name="id">Id único do overlay — mesmo passado pro elemento DOM.
    /// Usado como chave no overlayStack do JS.</param>
    /// <param name="selector">Selector CSS pra encontrar o elemento overlay no DOM.
    /// Default <c>"#" + id</c> (assume que o elemento tem <c>id="@Id"</c>).</param>
    /// <param name="scrollTarget">Elemento alvo do scroll lock. Default <c>"html"</c>
    /// (correto pra overlays viewport-level). Use <c>"body"</c> ou um selector
    /// específico se o overlay é local.</param>
    internal OverlayLifecycle(IOmniOverlayJsModule js, ScrollManager scroll, string id,
        string? selector = null, string scrollTarget = "html")
    {
        _js = js ?? throw new ArgumentNullException(nameof(js));
        _scroll = scroll ?? throw new ArgumentNullException(nameof(scroll));
        _id = id ?? throw new ArgumentNullException(nameof(id));
        _selector = selector ?? $"#{id}";
        _scrollTarget = scrollTarget;
    }

    /// <summary>
    /// Engaja: lock scroll (opcional) + registra Esc handler / focus trap /
    /// autofocus inteligente via <c>omniBlazor.setupOverlay</c>. Idempotente —
    /// chamadas repetidas são no-op enquanto já ativo.
    /// </summary>
    /// <typeparam name="T">Tipo do componente Blazor que recebe o callback Esc.</typeparam>
    /// <param name="dotnetRef">Reference pro componente — owns dispose dele.</param>
    /// <param name="escMethod">Nome do método [JSInvokable] a chamar quando Esc.
    /// Default <c>"OnEscape"</c>.</param>
    /// <param name="lockScroll">Se <c>true</c> (default), bloqueia scroll. Setar
    /// false pra overlays decorativos que não querem prender o scroll.</param>
    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(OverlayEscapePayload<>))]
    public async Task ActivateAsync<T>(DotNetObjectReference<T> dotnetRef,
        string escMethod = "OnEscape", bool lockScroll = true) where T : class
    {
        if (_disposed || _isActive) return;
        _isActive = true;
        await _gate.WaitAsync();
        try
        {
            _ownsScroll = lockScroll;
            if (lockScroll) await _scroll.LockScrollAsync(_scrollTarget);
            if (_disposed) return;
            await _js.InvokeAsync<bool>("setupOverlay", _id, _selector,
                new OverlayEscapePayload<T> { Dotnet = dotnetRef, Method = escMethod });
        }
        catch (JSDisconnectedException) { }
        catch (InvalidOperationException) { }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeactivateAsync()
    {
        if (!_isActive) return;
        _isActive = false;
        await _gate.WaitAsync();
        try
        {
            await _js.InvokeAsync<bool>("teardownOverlay", _id);
        }
        // Expiring a server circuit can cancel JS before it reports disconnection.
        catch (OperationCanceledException) when (_disposed) { }
        catch (JSDisconnectedException) { }
        catch (InvalidOperationException) { }
        finally
        {
            if (_ownsScroll)
            {
                _ownsScroll = false;
                await _scroll.UnlockScrollAsync(_scrollTarget);
            }
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await DeactivateAsync();
        // A previous close may have already changed IsActive while still awaiting JS.
        await _gate.WaitAsync();
        _gate.Dispose();
    }
}
