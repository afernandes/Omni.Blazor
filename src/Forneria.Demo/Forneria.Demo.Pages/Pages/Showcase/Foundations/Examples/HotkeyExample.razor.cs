using Microsoft.AspNetCore.Components.Web;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class HotkeyExample
{
    private string _status = "";
    private void ShortcutPressed(KeyboardEventArgs args) => _status = $"Atalho · {args.Key}";
}
