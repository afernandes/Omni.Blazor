namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

internal sealed class TerminalOrder
{
    public string? Product { get; set; }
    public IEnumerable<int>? Destinations { get; set; }
}
