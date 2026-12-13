using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class PopoverExample
{
    private bool _open;
    private string _status = "";
    private void Archive()
    {
        _open = false;
        _status = "Arquivado";
    }
}
