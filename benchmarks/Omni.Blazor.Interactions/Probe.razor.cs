using System.Text.Json;

namespace Omni.Blazor.Interactions;

public partial class Probe : IDisposable
{
    [Microsoft.AspNetCore.Components.Inject]
    private CircuitCounters Counters { get; set; } = default!;

    void IDisposable.Dispose() => Counters.RecordDisposal();

    private readonly List<WeakReference> _references = [];
    private Workload? _workload;
    private bool _mounted;
    private string? _sample;
    private int _cycles;
    private int _settled;
    private int _previousAlive;

    private void Settle() => _settled = _cycles;

    private void Toggle()
    {
        if (_workload is not null)
        {
            _references.Add(new WeakReference(_workload));
            _workload.TrackComponents(_references);
            _workload = null;
            _cycles++;
        }
        _mounted = !_mounted;
    }

    private void Collect()
    {
        if (_mounted) return;
        long bytes = GC.GetTotalMemory(forceFullCollection: true);
        _sample = JsonSerializer.Serialize(new
        {
            cycles = _cycles,
            bytes,
            tracked = _references.Count,
            previous = _references.Take(_previousAlive).Count(reference => reference.IsAlive),
            alive = _references.Count(reference => reference.IsAlive)
        });
        _references.RemoveAll(reference => !reference.IsAlive);
        _previousAlive = _references.Count;
    }
}
