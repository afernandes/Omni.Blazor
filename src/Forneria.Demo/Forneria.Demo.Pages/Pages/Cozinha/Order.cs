namespace Forneria.Demo.Pages.Pages.Cozinha;

internal sealed class Order
{
    public int Id { get; set; }
    public string Type { get; set; } = "";    // delivery | table | counter
    public int? TableNum { get; set; }
    public string Customer { get; set; } = "";
    public string Meta { get; set; } = "";
    public string? Obs { get; set; }
    public int Elapsed { get; set; }          // segundos
    public List<Item> Items { get; set; } = new();
    public string? ForceStatus { get; set; }  // ready (manual)
    public bool Delivered { get; set; }
}
