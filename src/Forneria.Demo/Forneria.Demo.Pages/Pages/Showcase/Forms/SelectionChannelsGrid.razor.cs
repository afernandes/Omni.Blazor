namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

public partial class SelectionChannelsGrid
{
    private static readonly string[] locations = ["Centro"];
    private static readonly string[] channels = ["Balcão", "Aplicativo", "Site", "Telefone", "Quiosque"];
    private IEnumerable<string>? selected;
}
