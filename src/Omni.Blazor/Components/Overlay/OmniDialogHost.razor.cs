using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniDialogHost
{
    // IDs of dialogs currently with focus trap + Esc + body lock engaged.
    // Diffed against Dialog.OpenDialogs/OpenSideDialog every render to
    // set up newly opened dialogs and tear down newly closed ones.
    private readonly HashSet<string> _activeOverlays = new();
    private IReadOnlyList<DialogReference> _renderedDialogs = [];
    private DialogReference? _renderedSideDialog;
    private readonly HashSet<string> _pendingFocus = new();
    private bool _observingActivation;
    private bool _disposed;
    private DotNetObjectReference<OmniDialogHost>? _selfRef;

    // Maps an active overlay id back to its DialogReference so OnEscape can
    // know which dialog to ask to close (top of stack is innermost).
    private readonly Dictionary<string, DialogReference> _overlayRefs = new();

    protected override void OnInitialized() => Dialog.OnChange += Refresh;

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        Dialog.OnChange -= Refresh;
        if (_observingActivation)
            await StopObservingActivationAsync();
        // Tear down any overlays still active when the host is disposed.
        foreach (var id in _activeOverlays.ToArray())
        {
            await TeardownAsync(id);
        }
        foreach (var id in _pendingFocus.ToArray())
            await ForgetPendingFocusAsync(id);
        _selfRef?.Dispose();
        _selfRef = null;
    }

    private void Refresh()
    {
        var opener = ButtonActivation.Current;
        ObserveTask(InvokeAsync(() => RefreshAsync(opener)), "OmniDialogHost.Refresh");
    }

    private async Task RefreshAsync(ElementReference? opener)
    {
        try
        {
            // Release focus while the closing dialog is still in the accessibility tree.
            foreach (var id in _activeOverlays.Reverse().ToArray())
            {
                if (Dialog.OpenSideDialog?.Id != id && !Dialog.OpenDialogs.Any(dialog => dialog.Id == id))
                    await TeardownAsync(id);
            }
            var dialogs = Dialog.OpenDialogs.ToList();
            if (Dialog.OpenSideDialog is { } side) dialogs.Add(side);
            foreach (var id in _pendingFocus.ToArray())
            {
                if (!dialogs.Any(dialog => dialog.Id == id))
                    await ForgetPendingFocusAsync(id);
            }
            foreach (var dialog in dialogs)
            {
                if (!_activeOverlays.Contains(dialog.Id) && _pendingFocus.Add(dialog.Id))
                {
                    try { await JS.InvokeAsync<bool>("captureOverlayFocus", dialog.Id, opener); }
                    catch (JSDisconnectedException) { return; }
                    catch (InvalidOperationException) { _pendingFocus.Remove(dialog.Id); }
                }
            }
            _renderedDialogs = Dialog.OpenDialogs.ToArray();
            _renderedSideDialog = Dialog.OpenSideDialog;
            StateHasChanged();
        }
        catch (Exception exception)
        {
            await DispatchExceptionAsync(exception);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _observingActivation = await JS.InvokeAsync<bool>("observeDialogActivation");
            if (_disposed && _observingActivation)
            {
                await StopObservingActivationAsync();
                return;
            }
        }
        // Build set of currently-open ids (main + side).
        var openIds = new HashSet<string>();
        foreach (var d in _renderedDialogs) openIds.Add(d.Id);
        if (_renderedSideDialog is { } side) openIds.Add(side.Id);

        // Setup newly opened (in openIds but not yet active).
        foreach (var d in _renderedDialogs)
        {
            if (!_activeOverlays.Contains(d.Id))
                await SetupAsync(d);
        }
        if (_renderedSideDialog is { } sd2 && !_activeOverlays.Contains(sd2.Id))
            await SetupAsync(sd2);

        // Teardown newly closed (active but not in openIds).
        foreach (var id in _activeOverlays.ToArray())
        {
            if (!openIds.Contains(id))
                await TeardownAsync(id);
        }
    }

    [System.Diagnostics.CodeAnalysis.DynamicDependency(
        System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicProperties,
        typeof(OverlayEscapePayload<OmniDialogHost>))]
    private async Task SetupAsync(DialogReference d)
    {
        _selfRef ??= DotNetObjectReference.Create(this);
        _activeOverlays.Add(d.Id);
        _overlayRefs[d.Id] = d;
        try
        {
            // Body scroll lock — each overlay adds one lock; ScrollManager
            // is counter-based, so nested overlays compose correctly.
            await Scroll.LockScrollAsync("html");
            // Focus trap + Esc handler. We only invoke OnEscape from JS if
            // the dialog opts in (CloseDialogOnEsc=true, default).
            await JS.InvokeAsync<bool>("setupOverlay",
                d.Id, "#" + d.Id,
                d.Options.CloseDialogOnEsc
                    ? new OverlayEscapePayload<OmniDialogHost> { Dotnet = _selfRef, Method = nameof(OnEscape) }
                    : null);
            _pendingFocus.Remove(d.Id);
        }
        catch { /* SSR / JS gone */ }
    }

    private async Task StopObservingActivationAsync()
    {
        _observingActivation = false;
        try { await JS.InvokeAsync<bool>("unobserveDialogActivation"); }
        catch (JSDisconnectedException) { }
    }

    private async Task ForgetPendingFocusAsync(string id)
    {
        _pendingFocus.Remove(id);
        try { await JS.InvokeAsync<bool>("forgetOverlayFocus", id); }
        catch (JSDisconnectedException) { }
        catch (InvalidOperationException) { }
    }

    private async Task TeardownAsync(string id)
    {
        _activeOverlays.Remove(id);
        _overlayRefs.Remove(id);
        try { await JS.InvokeAsync<bool>("teardownOverlay", id); } catch { }
        try { await Scroll.UnlockScrollAsync("html"); } catch { }
    }

    /// <summary>Invoked by JS when Esc is pressed inside an active overlay.
    /// We close the dialog whose id matches the topmost active overlay
    /// (innermost in z-order: side dialog wins over main, last opened main wins
    /// otherwise — matches user expectation that Esc closes "the dialog I see").</summary>
    [JSInvokable]
    public Task OnEscape()
    {
        // Side dialog has higher z and stacks on top → close it first.
        if (Dialog.OpenSideDialog is not null)
        {
            Dialog.CloseSide(null);
            return Task.CompletedTask;
        }
        // Otherwise, close the last opened main dialog (top of stack).
        if (Dialog.OpenDialogs.Count > 0)
        {
            Dialog.Close(null);
        }
        return Task.CompletedTask;
    }

    private void OverlayClick(DialogReference d)
    {
        if (d.Options.CloseDialogOnOverlayClick) Dialog.Close(null);
    }

    private void SideOverlayClick(DialogReference d)
    {
        if (d.Options.CloseDialogOnOverlayClick) Dialog.CloseSide(null);
    }

    private string DialogCss(DialogReference d) => "omni-dialog " + (d.Options.CssClass ?? "");
    private string DialogStyle(DialogReference d)
    {
        var s = new List<string>();
        if (!string.IsNullOrEmpty(d.Options.Width)) s.Add($"width:{d.Options.Width}");
        if (!string.IsNullOrEmpty(d.Options.Height)) s.Add($"height:{d.Options.Height}");
        if (!string.IsNullOrEmpty(d.Options.Style)) s.Add(d.Options.Style!);
        return string.Join(';', s);
    }
    private string SideCss(DialogReference d)
    {
        var side = (d.Options as SideDialogOptions)?.Position == SidePosition.Left ? " omni-side-dialog-left" : "";
        return "omni-side-dialog" + side + " " + (d.Options.CssClass ?? "");
    }
}
