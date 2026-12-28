using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Forneria.Demo.Pages.Pages.Showcase.Inputs;

public partial class VirtualKeyboardIntegration
{
    private static readonly int[] Rows = [1];
    private bool _rowMode;
    private string _product = "Café";
    private string _batch = "A";
    private VirtualKeyboardGridEditor? _productEditor;
    private VirtualKeyboardGridEditor? _batchEditor;

    private void Save(int row)
    {
        _product = _productEditor?.Draft ?? _product;
        _batch = _batchEditor?.Draft ?? _batch;
    }

    private readonly KeyboardReference _reference = new();
    private OmniForm<KeyboardReference>? _form;
    private string? _confirmed;

    private async Task CheckAsync(EditContext context, ValidationMessageStore messages)
    {
        var code = _reference.Code?.Trim();
        await Task.Yield();
        if (string.Equals(code, "x", StringComparison.OrdinalIgnoreCase))
            messages.Add(context.Field(nameof(KeyboardReference.Code)), "Referência indisponível.");
    }

    private DateOnly? _date;
    private DateOnly? _from;
    private DateOnly? _to;
    private TimeOnly _time = new(10, 30);
}
