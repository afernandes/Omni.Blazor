namespace Forneria.Demo.Pages.Pages.Cozinha;

internal sealed class Item
{
    public string Name { get; set; } = "";
    public int Qty { get; set; }
    public List<string> Mods { get; set; } = new();
    public string? Obs { get; set; }
    public bool Done { get; set; }
}
