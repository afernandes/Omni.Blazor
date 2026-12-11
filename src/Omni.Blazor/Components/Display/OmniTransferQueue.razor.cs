using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniTransferQueue
{
    /// <summary>Queue owned and asynchronously disposed by the application; the view only subscribes to state.</summary>
    [Parameter, EditorRequired] public TransferQueueController? Controller { get; set; }
    /// <summary>Heading and accessible label.</summary>
    [Parameter] public string? Title { get; set; }
    private TransferQueueController? _attached;
    private IReadOnlyList<TransferSnapshot> _items = [];
    private bool _disposed;
    private string RootCss => CssBuilder.Default("omni-transfer-queue").AddClass(Class).Build();
    protected override void OnInitialized()
        => RegisterParameter<TransferQueueController?>(nameof(Controller)).WithParameter(() => Controller).WithChangeHandler(Attach).Attach();
    private void Attach()
    {
        if (_attached is not null) _attached.Changed -= OnChanged;
        _attached = Controller;
        if (_attached is not null) _attached.Changed += OnChanged;
        _items = _attached?.Items ?? [];
        StateHasChanged();
    }
    private void OnChanged()
    {
        if (_disposed) return;
        ObserveTask(InvokeAsync(() => { if (!_disposed) { _items = _attached?.Items ?? []; StateHasChanged(); } }), "OmniTransferQueue.Changed");
    }
    private void Retry(string id) => Controller?.Retry(id);
    private void Remove(string id) => Controller?.Remove(id);
    private string Describe(TransferState state) => state switch
    {
        TransferState.Queued => Texts.TransferQueued,
        TransferState.Running => Texts.TransferRunning,
        TransferState.Completed => Texts.TransferCompleted,
        TransferState.Canceled => Texts.TransferCanceled,
        _ => Texts.TransferFailed
    };
    /// <inheritdoc />
    public void Dispose() { _disposed = true; if (_attached is not null) _attached.Changed -= OnChanged; }
}
