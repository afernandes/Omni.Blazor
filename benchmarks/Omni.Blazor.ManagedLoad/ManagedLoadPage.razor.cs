using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.ManagedLoad;

public partial class ManagedLoadPage
{
    private static readonly int[] Sizes = [50, 100, 500];
    private readonly List<WeakReference> _released = [];
    private LoadField[] _fields = [];
    private OmniForm<LoadField[]>? _form;
    private int _round, _pass, _errors, _live;
    private long _bytes;
    private readonly Guid _instance = Guid.NewGuid();
    private bool _ready, _isolated, _windows;
    private int _built, _delay, _total;

    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(10) };
    private OmniDataGrid<LoadField>? _continuous;
    private bool _http;

    private void MountHttp()
    {
        Release();
        _http = true;
        _total = 1_000_000;
    }

    private static async ValueTask<GridLoadResult<LoadField>> HttpRowsAsync(GridState<LoadField> state, CancellationToken token)
    {
        var url = $"http://127.0.0.1:53979/rows?skip={state.Skip}&top={state.Top}";
        var result = await Client.GetFromJsonAsync<JsonElement>(url, token);
        var rows = result.GetProperty("rows").EnumerateArray()
            .Select(row => new LoadField(row[0].GetInt32()) { Value = row[1].GetString()! })
            .ToArray();
        return new GridLoadResult<LoadField>(rows, result.GetProperty("total").GetInt32());
    }

    private async ValueTask<GridLoadResult<LoadField>> ContinuousAsync(GridState<LoadField> state, CancellationToken token)
    {
        if (_http) return await HttpRowsAsync(state, token);
        int total = _total;
        await Task.Delay(state.Skip == 0 ? 25 : state.Skip > total / 2 ? 120 : 300, token);
        int count = Math.Clamp(total - state.Skip, 0, state.Top);
        var rows = Enumerable.Range(state.Skip + 1, count)
            .Select(i => new LoadField(i) { Value = $"Item {i}" }).ToArray();
        return new GridLoadResult<LoadField>(rows, total);
    }
    private static readonly int[] Delays = [25, 125, 300];

    private string FieldId(LoadField field)
    {
        _built++;
        return $"field-{field.Number}";
    }

    private static async ValueTask<ItemsProviderResult<LoadField>> LoadWindowAsync(ItemsProviderRequest request)
    {
        const int total = 100_000;
        int count = Math.Clamp(total - request.StartIndex, 0, request.Count);
        await Task.Delay(request.StartIndex is > 0 and < 60_000 ? 300 : 25, request.CancellationToken);
        return new ItemsProviderResult<LoadField>(
            Enumerable.Range(request.StartIndex + 1, count)
                .Select(i => new LoadField(i) { Value = $"Item {i}" }), total);
    }

    private async ValueTask<GridLoadResult<LoadField>> LoadAsync(GridState<LoadField> state, CancellationToken token)
    {
        int delay = _delay;
        await Task.Delay(delay, token);
        var rows = Enumerable.Range(state.Skip + 1, state.Top)
            .Select(i => new LoadField(i) { Value = $"remote-{delay}-{i}" }).ToArray();
        return new GridLoadResult<LoadField>(rows, 100_000);
    }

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
        _delay = 0;
        _windows = false;
        _total = 0;
        _http = false;
        if (_continuous is not null) _released.Add(new WeakReference(_continuous));
        _continuous = null;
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

    private async Task<int> CheckAsync()
    {
        if (_form is null) throw new InvalidOperationException();
        await _form.ValidateAsync();
        _pass++;
        return _errors;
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
