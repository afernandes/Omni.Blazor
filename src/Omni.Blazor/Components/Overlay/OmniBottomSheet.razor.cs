using System.Diagnostics.CodeAnalysis;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniBottomSheet
{
    private readonly SemaphoreSlim _renderGate = new(1, 1);
    private bool _disposed;
    private bool _lockedScroll;
    private bool _dragAttached;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await _renderGate.WaitAsync();
        try
        {
            if (_disposed) return;

            var desktop = _isOpen && Adaptive != BottomSheetAdaptive.Always &&
                Breakpoints.Current.AtLeast(DesktopBreakpoint);
            var modal = Variant == BottomSheetVariant.Modal;
            if (desktop != _useDesktopFallback)
            {
                _useDesktopFallback = desktop;
                await DeactivateSheetAsync();
                if (!_disposed) StateHasChanged();
                return;
            }

            if (!_isOpen || (_lifecycle is not null && modal != _lockedScroll))
                await DeactivateSheetAsync();
            if (!_isOpen || _disposed) return;

            _selfRef ??= DotNetObjectReference.Create(this);
            if (_lifecycle is null)
            {
                _lockedScroll = modal;
                _lifecycle = new OverlayLifecycle(JS, Scroll, _id, $"[data-omni-sheet='{_id}']");
                await _lifecycle.ActivateAsync(_selfRef, nameof(OnEscInternal), lockScroll: modal);
            }

            if (!_disposed && _isOpen)
                await SetDragAsync(ShowDragHandle && !desktop);
        }
        finally
        {
            _renderGate.Release();
        }
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(BottomSheetDragPayload))]
    private async Task SetDragAsync(bool attach)
    {
        if (_dragAttached == attach) return;
        try
        {
            if (attach)
                await JS.InvokeVoidAsync("bottomSheetAttachDrag", _handleEl, _selfRef,
                    new BottomSheetDragPayload { OnSnap = nameof(OnDragEndInternal) });
            else
                await JS.InvokeVoidAsync("bottomSheetDetachDrag", _handleEl);
            _dragAttached = attach;
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or OperationCanceledException)
        {
            // The element or circuit may already be gone when a render closes the sheet.
            _dragAttached = false;
        }
    }

    private async Task DeactivateSheetAsync()
    {
        await SetDragAsync(false);
        if (_lifecycle is null) return;
        await _lifecycle.DeactivateAsync(unlockScroll: _lockedScroll);
        _lifecycle = null;
        _lockedScroll = false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await _renderGate.WaitAsync();
        try
        {
            await DeactivateSheetAsync();
        }
        finally
        {
            _selfRef?.Dispose();
            _selfRef = null;
            _renderGate.Release();
            _renderGate.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
