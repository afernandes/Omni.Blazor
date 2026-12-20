using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Interactions;

public partial class TrialScreen
{
    [Inject] private NavigationProbe Tracker { get; set; } = default!;
    [Parameter] public string Screen { get; set; } = "";

    private RecoveryGrid? _editor;
    private Workload? _list;
    private string? _result;
    private readonly RecoveryRow _model = new() { Name = "Ana" };
    private bool _validating;

    private async Task ValidateAsync(EditContext context, ValidationMessageStore messages, CancellationToken token)
    {
        _validating = true;
        await InvokeAsync(StateHasChanged);
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(30), token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            Tracker.Cancelled++;
            throw;
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (!firstRender) return;
        if (Screen == "pending")
            Tracker.References.Add(new WeakReference(this));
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
