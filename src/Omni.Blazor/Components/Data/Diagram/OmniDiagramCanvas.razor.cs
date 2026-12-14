using Microsoft.JSInterop;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniDiagramCanvas
{
    private readonly SemaphoreSlim _interopGate = new(1, 1);
    private bool _disposed;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed) return;
        await _interopGate.WaitAsync();
        try
        {
            if (_disposed) return;
            if (firstRender)
            {
                _selfRef = DotNetObjectReference.Create(this);
                _instance = await JS.InitializeAsync(Id, _selfRef, new DiagramInitPayload
                {
                    ReadOnly = ReadOnly,
                    PayloadFormat = DropPayloadFormat,
                    X = _viewport.X,
                    Y = _viewport.Y,
                    Zoom = _viewport.Zoom,
                });
            }

            if (_disposed || _instance is null) return;
            if (FitOnMount && !_fitted && Nodes.Count > 0)
            {
                _fitted = true;
                await FitToViewAsync();
            }

            if (!_disposed && !firstRender)
                await _instance.InvokeVoidAsync("refreshOverlay");
        }
        catch (JSException) when (_disposed)
        {
            // The browser may have removed the canvas while importing its module.
        }
        finally
        {
            _interopGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        // Keep the receiver alive through serialization and release even a late JS instance.
        await _interopGate.WaitAsync();
        try
        {
            if (_instance is not null)
            {
                await using var instance = _instance;
                _instance = null;
                await instance.InvokeVoidAsync("dispose");
            }
        }
        catch (JSDisconnectedException)
        {
            // Circuit closed.
        }
        finally
        {
            _selfRef?.Dispose();
            _selfRef = null;
            _interopGate.Release();
            _interopGate.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
