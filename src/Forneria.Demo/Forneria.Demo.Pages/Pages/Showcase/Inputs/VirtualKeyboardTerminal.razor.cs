using Microsoft.AspNetCore.Components.Web;

namespace Forneria.Demo.Pages.Pages.Showcase.Inputs;

public partial class VirtualKeyboardTerminal
{
    private string? _code;
    private string? _last;
    private int _count;

    private void ReadCode(KeyboardEventArgs args)
    {
        if (args.Key != "Enter" || args.Repeat || string.IsNullOrWhiteSpace(_code)) return;

        _last = _code;
        _count++;
        _code = string.Empty;
    }
}
