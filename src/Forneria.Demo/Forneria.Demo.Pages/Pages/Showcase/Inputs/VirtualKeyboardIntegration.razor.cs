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
}
