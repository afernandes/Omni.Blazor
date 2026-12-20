using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Forneria.Demo.Pages.ManagedLoad;

public partial class ManagedLoadPage
{
    private static readonly int[] Sizes = [50, 100, 500];
    private readonly List<WeakReference> _released = [];
    private LoadField[] _fields = [];
    private OmniForm<LoadField[]>? _form;
    private int _round, _pass, _errors, _live;
    private long _bytes;
    private bool _ready;

    protected override void OnAfterRender(bool firstRender)
    {
        if (!firstRender) return;
        _ready = true;
        StateHasChanged();
    }

    private void Mount(int size)
    {
        Release();
        _fields = Enumerable.Range(1, size).Select(n => new LoadField(n)).ToArray();
    }

    private LoadField[] _rows = [];
    private OmniDataGrid<LoadField>? _grid;
    private TaskCompletionSource? _pending;
    private int _saves, _version;

    private void MountGrid()
    {
        Release();
        _rows = Enumerable.Range(1, 100_000).Select(n => new LoadField(n)).ToArray();
    }

    private void ReplaceRows()
    {
        _rows = (LoadField[])_rows.Clone();
        _rows[0] = new LoadField(1) { Value = $"V{++_version}" };
    }

    private Task SaveAsync(LoadField row)
    {
        if (row.Value != "Update" || _pending is not null)
            throw new InvalidOperationException("Unexpected save.");
        _saves++;
        _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        return _pending.Task.WaitAsync(TimeSpan.FromSeconds(15));
    }

    private void Complete()
    {
        _pending?.TrySetResult();
        _pending = null;
    }

    private void Release()
    {
        Complete();
        if (_grid is not null) _released.Add(new WeakReference(_grid));
        _grid = null;
        _rows = [];
        _version = _saves = 0;
        if (_form is not null) _released.Add(new WeakReference(_form));
        _form = null;
        _fields = [];
        _pass = _errors = 0;
    }

    private void Validate(EditContext context, ValidationMessageStore messages)
    {
        _errors = 0;
        foreach (var field in _fields)
        {
            if (!string.IsNullOrWhiteSpace(field.Value)) continue;
            messages.Add(new FieldIdentifier(field, nameof(LoadField.Value)), "Obrigatório");
            _errors++;
        }
    }

    private async Task CheckAsync()
    {
        if (_form is null) return;
        await _form.ValidateAsync();
        _pass++;
    }

    private void Sample()
    {
        GC.Collect();
        _bytes = GC.GetTotalMemory(false);
        _released.RemoveAll(reference => !reference.IsAlive);
        _live = _released.Count;
        _round++;
    }
}
