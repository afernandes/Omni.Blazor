using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Interactions;

public partial class TrialScreen
{
    [Inject] private NavigationProbe Tracker { get; set; } = default!;
    [Parameter] public string Screen { get; set; } = "";

    private RecoveryGrid? _editor;
    private Workload? _list;
    private string? _result;

    protected override void OnAfterRender(bool firstRender)
    {
        if (!firstRender) return;
        if (_editor is not null)
        {
            Tracker.References.Add(new WeakReference(_editor));
            Tracker.References.Add(new WeakReference(_editor.Grid ?? throw new InvalidOperationException()));
        }
        if (_list is not null)
        {
            Tracker.References.Add(new WeakReference(_list));
            _list.TrackComponents(Tracker.References);
        }
    }

    private void Sample()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        _result = $"{Tracker.References.Count}/{Tracker.References.Count(reference => reference.IsAlive)}";
    }
}
