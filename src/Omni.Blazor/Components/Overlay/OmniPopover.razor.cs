using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.State;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniPopover
{
    internal bool IsPanelOpen => _open;
    /// <summary>Accessible name for the dialog when the trigger has no usable text.</summary>
    [Parameter] public string? PanelAriaLabel { get; set; }

    /// <summary>IDs naming the dialog. Takes precedence over PanelAriaLabel and the trigger.</summary>
    [Parameter] public string? PanelLabelledBy { get; set; }

    private string? EffectiveLabelledBy => !string.IsNullOrWhiteSpace(PanelLabelledBy)
        ? PanelLabelledBy
        : string.IsNullOrWhiteSpace(PanelAriaLabel) ? _id + "-trigger" : null;

    internal string PanelId => $"{_id}-panel";

    private bool _closingFromKeyboard;

    private Task HandlePanelKeyAsync(KeyboardEventArgs args) =>
        args.Key == "Escape" ? CloseFromKeyboardAsync() : Task.CompletedTask;

    private async Task CloseFromKeyboardAsync()
    {
        // Both the local handler and the global registration may see the same key.
        if (!_open || _closingFromKeyboard) return;
        _closingFromKeyboard = true;
        try
        {
            try { await JS.InvokeVoidAsync("restorePopoverTrigger", _wrapRef); }
            catch (JSDisconnectedException) { }
            await CloseAsync();
        }
        finally
        {
            _closingFromKeyboard = false;
        }
    }

    // The trigger may receive Escape before the global JS registration completes.
    private Task HandleTriggerKeyAsync(KeyboardEventArgs args) =>
        _open && args.Key == "Escape" ? CloseAsync() : Task.CompletedTask;

    /// <summary>Elemento gatilho que abre/fecha o popover ao clicar (slot obrigatório).</summary>
    [Parameter, EditorRequired] public RenderFragment? Trigger { get; set; }
    /// <summary>Conteúdo do popover (links, formulário, menu).</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
    /// <summary>Lado preferido do popover em relação ao trigger. Default <c>Bottom</c> (auto-flip se faltar espaço).</summary>
    [Parameter] public PopoverPosition Position { get; set; } = PopoverPosition.Bottom;
    /// <summary>Estado aberto/fechado. Two-way via <c>@@bind-Open</c>.</summary>
    [Parameter] public bool Open { get; set; }
    /// <summary>Disparado quando o estado aberto/fechado muda.</summary>
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }
    /// <summary>Largura CSS fixa do popover (ex.: <c>"240px"</c>). Quando null, ajusta ao conteúdo.</summary>
    [Parameter] public string? Width { get; set; }
    /// <summary>Se um clique no conteúdo deve fechar o popover. Default <c>false</c> (atualmente não consumido pela lógica — o conteúdo usa <c>stopPropagation</c>).</summary>
    [Parameter] public bool CloseOnContentClick { get; set; }

    /// <summary>Mostra setinha (estilo tooltip/balão). Default <c>true</c>.
    /// Para menus dropdown, defina <c>false</c> — visual mais limpo, sem o "balão".</summary>
    [Parameter] public bool ShowArrow { get; set; } = true;

    /// <summary>Alinha o popover ao FIM (direita) do trigger ao invés do começo (esquerda).
    /// Útil para split buttons cujo trigger fica à direita: AlignEnd=true faz o popover
    /// crescer para a esquerda, evitando overflow no canto direito da tela.</summary>
    [Parameter] public bool AlignEnd { get; set; }

    /// <summary>Distância (px) entre o trigger e o popover. Default <c>8</c> (tooltip-like).
    /// Para dropdown menus, use 2-4 para parecer "grudado" no botão.</summary>
    [Parameter] public int Offset { get; set; } = 8;

    private bool _open;
    private readonly SemaphoreSlim _registrationGate = new(1, 1);
    private bool _requiresJsCleanup;
    private ElementReference _wrapRef;
    private string _id = $"pp-{Guid.NewGuid():N}";
    private DotNetObjectReference<OmniPopover>? _dotnetRef;
    private readonly ParameterState<bool> _openState;
    private int _disposeState;

    public OmniPopover()
    {
        _dotnetRef = DotNetObjectReference.Create(this);
        // ParameterState fires its handler only when the *consumer* mutates
        // the Open parameter — never when a re-render re-passes the same value.
        // That eliminates the bug where typing into a sibling input would
        // collapse the popover.
        _openState = RegisterParameter<bool>(nameof(Open))
            .WithParameter(() => Open)
            .WithEventCallback(() => OpenChanged)
            .WithChangeHandler(args => _open = args.Value)
            .Attach();
    }

    private string RootCss => CssBuilder.Default("omni-popover-wrap")
        .AddClass("omni-popover-open", _open)
        .AddClass(Class)
        .Build();

    private string PopoverCss => CssBuilder.Default("omni-popover")
        .AddClass(Position switch
        {
            PopoverPosition.Top => "omni-popover-top",
            PopoverPosition.Left => "omni-popover-left",
            PopoverPosition.Right => "omni-popover-right",
            _ => "omni-popover-bottom"
        })
        .AddClass("omni-popover-no-arrow", !ShowArrow)
        .AddClass("omni-popover-align-end", AlignEnd)
        .Build();

    private string PopoverInlineStyle
    {
        get
        {
            var parts = new List<string>(3) { $"--omni-popover-offset:{Offset}px" };
            if (Width is not null) parts.Add($"width:{Width}");
            return string.Join(';', parts);
        }
    }

    private Task ToggleAsync()
    {
        return _open ? CloseAsync() : OpenAsync();
    }

    private async Task OpenAsync()
    {
        if (_open || _disposeState != 0) return;
        _open = true;
        StateHasChanged();
        if (OpenChanged.HasDelegate) await OpenChanged.InvokeAsync(true);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposeState != 0) return;
        await _registrationGate.WaitAsync();
        try
        {
            if (_disposeState != 0) return;
            if (!_open)
            {
                await ReleaseRegistrationsAsync();
                return;
            }
            if (_requiresJsCleanup) return;
            _requiresJsCleanup = true;
            await JS.InvokeVoidAsync("popoverRegister", _wrapRef);
            await JS.InvokeVoidAsync("popoverAutoFlip", _wrapRef);
            if (_disposeState != 0) return;
            await JS.InvokeVoidAsync("registerClickOutside",
                _id, $"[data-omni-ppid=\"{_id}\"]", _dotnetRef, "OnClickOutsideAsync");
            if (_disposeState != 0) return;
            await JS.InvokeVoidAsync("registerEsc", _id, _dotnetRef, "OnEscAsync");
        }
        catch (JSDisconnectedException) { }
        catch (InvalidOperationException) { }
        finally
        {
            _registrationGate.Release();
        }
    }

    [JSInvokable]
    public Task OnClickOutsideAsync() => CloseAsync();

    [JSInvokable]
    public Task OnEscAsync() => CloseFromKeyboardAsync();

    private async Task CloseAsync()
    {
        if (!_open) return;
        _open = false;
        StateHasChanged();
        if (OpenChanged.HasDelegate) await OpenChanged.InvokeAsync(false);
    }

    private async ValueTask ReleaseRegistrationsAsync()
    {
        if (!_requiresJsCleanup) return;
        _requiresJsCleanup = false;
        await UnregisterAsync("unregisterClickOutside", _id);
        await UnregisterAsync("unregisterEsc", _id);
        await UnregisterAsync("popoverUnregister", _wrapRef);
    }

    private async ValueTask UnregisterAsync(string method, object target)
    {
        // A failed registration cleanup must not strand the remaining handlers.
        try { await JS.InvokeVoidAsync(method, target); }
        catch (OperationCanceledException) { }
        catch (JSException) { }
        catch (InvalidOperationException) { }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposeState, 1) != 0) return;
        _open = false;
        await _registrationGate.WaitAsync();
        try
        {
            await ReleaseRegistrationsAsync();
        }
        finally
        {
            Interlocked.Exchange(ref _dotnetRef, null)?.Dispose();
            _registrationGate.Dispose();
        }
    }
}
