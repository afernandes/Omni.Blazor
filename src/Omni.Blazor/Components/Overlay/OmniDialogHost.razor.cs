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
    private bool _activating;
    private readonly HashSet<string> _pendingFocus = new();
    private bool _observingActivation;
    private bool _disposed;
    private DotNetObjectReference<OmniDialogHost>? _selfRef;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        Dialog.OnChange += Refresh;
        _renderedDialogs = Snapshot();
    }

    private IReadOnlyList<DialogReference> Snapshot()
    {
        if (Dialog.OpenSideDialog is not { } side)
            return Dialog.OpenDialogs.ToArray();

        var dialogs = Dialog.OpenDialogs.ToList();
        int index = dialogs.FindIndex(dialog => dialog.Sequence > side.Sequence);
        dialogs.Insert(index < 0 ? dialogs.Count : index, side);
        return dialogs;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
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

    private bool IsOpen(DialogReference dialog) =>
        dialog.IsSide ? ReferenceEquals(Dialog.OpenSideDialog, dialog) : Dialog.OpenDialogs.Contains(dialog);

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
            var dialogs = Snapshot();
            foreach (var id in _pendingFocus.ToArray())
            {
                if (!dialogs.Any(dialog => dialog.Id == id))
                    await ForgetPendingFocusAsync(id);
            }
            foreach (var dialog in dialogs)
            {
                if (_disposed) return;
                if (IsOpen(dialog) && !_activeOverlays.Contains(dialog.Id) && _pendingFocus.Add(dialog.Id))
                {
                    try { await JS.InvokeAsync<bool>("captureOverlayFocus", dialog.Id, opener); }
                    catch (JSDisconnectedException) { return; }
                    catch (InvalidOperationException) { _pendingFocus.Remove(dialog.Id); }
                }
            }
            if (_disposed) return;
            _renderedDialogs = Snapshot();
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
        // Renders can overlap while JS is pending. Only one pass establishes focus
        // traps in opening order. RefreshAsync owns removal before the DOM changes.
        if (_activating || _disposed) return;
        _activating = true;
        try
        {
            IReadOnlyList<DialogReference> rendered;
            do
            {
                rendered = _renderedDialogs;
                foreach (var dialog in rendered)
                {
                    if (_disposed) return;
                    if (!ReferenceEquals(rendered, _renderedDialogs)) break;
                    if (!_activeOverlays.Contains(dialog.Id) && IsOpen(dialog))
                        await SetupAsync(dialog);
                }
            }
            while (!ReferenceEquals(rendered, _renderedDialogs));
        }
        finally
        {
            _activating = false;
        }
    }

    [System.Diagnostics.CodeAnalysis.DynamicDependency(
        System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicProperties,
        typeof(OverlayEscapePayload<OmniDialogHost>))]
    private async Task SetupAsync(DialogReference d)
    {
        _selfRef ??= DotNetObjectReference.Create(this);
        _activeOverlays.Add(d.Id);
        try
        {
            // Body scroll lock — each overlay adds one lock; ScrollManager
            // is counter-based, so nested overlays compose correctly.
            await Scroll.LockScrollAsync("html");
            if (_disposed || !_activeOverlays.Contains(d.Id)) return;
            // Explicit false also prevents implicit activation of a cancel button.
            await JS.InvokeAsync<bool>("setupOverlay",
                d.Id, "#" + d.Id,
                d.Options.CloseDialogOnEsc
                    ? new OverlayEscapePayload<OmniDialogHost> { Dotnet = _selfRef, Method = nameof(OnOverlayEscape), IncludeId = true }
                    : false);
            _pendingFocus.Remove(d.Id);
        }
        catch { /* SSR / JS gone */ }
    }

    private async Task StopObservingActivationAsync()
    {
        _observingActivation = false;
        try { await JS.InvokeAsync<bool>("unobserveDialogActivation"); }
        catch (JSDisconnectedException) { }
        catch (OperationCanceledException) when (_disposed) { }
    }

    private async Task ForgetPendingFocusAsync(string id)
    {
        _pendingFocus.Remove(id);
        try { await JS.InvokeAsync<bool>("forgetOverlayFocus", id); }
        catch (JSDisconnectedException) { }
        catch (OperationCanceledException) when (_disposed) { }
        catch (InvalidOperationException) { }
    }

    private async Task TeardownAsync(string id)
    {
        if (!_activeOverlays.Remove(id)) return;
        try { await JS.InvokeAsync<bool>("teardownOverlay", id); } catch { }
        try { await Scroll.UnlockScrollAsync("html"); } catch { }
    }

    /// <summary>Invoked by JS when Esc is pressed inside an active overlay.
    /// We close the dialog whose id matches the topmost active overlay
    /// (innermost in z-order: side dialog wins over main, last opened main wins
    /// otherwise — matches user expectation that Esc closes "the dialog I see").</summary>
    [JSInvokable]
    public Task OnEscape() => OnOverlayEscape(Dialog.Topmost()?.Id);

    [JSInvokable]
    public Task OnOverlayEscape(string? id)
    {
        if (!_disposed && Dialog.Topmost() is { } current &&
            current.Id == id && current.Options.CloseDialogOnEsc)
            Dialog.Close();

        return Task.CompletedTask;
    }

    private void CloseIfTopmost(DialogReference dialog)
    {
        if (!_disposed && ReferenceEquals(dialog, Dialog.Topmost()))
            Dialog.Close();
    }

    private void OverlayClick(DialogReference dialog)
    {
        if (dialog.Options.CloseDialogOnOverlayClick)
            CloseIfTopmost(dialog);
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
