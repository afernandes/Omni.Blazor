namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

public sealed class Orcamento
{
    public int Quantidade { get; set; } = 2;
    public decimal Preco { get; set; } = 15.25m;
    public decimal Total { get; private set; }
    public bool Entrega { get; set; }
    public string Endereco { get; set; } = "";

    public void Recalcular() => Total = Quantidade is >= 1 and <= 10000 && Preco is >= 0m and <= 1000000m
        ? decimal.Round(Quantidade * Preco, 2, MidpointRounding.ToEven) : 0m;
}
