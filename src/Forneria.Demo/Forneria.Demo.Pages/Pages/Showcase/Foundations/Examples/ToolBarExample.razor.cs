using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class ToolBarExample
{
    private string _status = "";

    private void RefreshList() => _status = "Lista atualizada";
}
