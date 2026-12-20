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

    private void Release()
    {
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
