namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

public partial class SalesScreen
{
    private static readonly Dictionary<string, decimal> Prices = new() { ["Café"] = 8.50m, ["Chá"] = 6.25m };
    private readonly Dictionary<string, int> _stock = new() { ["Café"] = 8, ["Chá"] = 4 };
    private readonly string[] _customers = ["Ana", "Bruno"];
    private readonly Dictionary<string, DateOnly?> _nextContact = new() { ["Ana"] = null, ["Bruno"] = null };
    private readonly List<(int Id, string Customer, string Product, int Quantity, decimal Total)> _sales = [];
    private string _customer = "Ana";
    private string _product = "Café";
    private int? _quantity = 1;

    private IEnumerable<(int Id, string Customer, string Product, int Quantity, decimal Total)> History =>
        _sales.Where(sale => sale.Customer == _customer);

    private bool CanSell => _quantity > 0 && _quantity <= _stock[_product];
    private decimal Total => decimal.Round(Prices[_product] * _quantity.GetValueOrDefault(), 2, MidpointRounding.ToEven);
    private static string Money(decimal amount) => "R$ " + amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

    private void Restock() => _stock[_product] += 5;

    private void Sell()
    {
        if (!CanSell || _quantity is not int count) return;
        _sales.Add((_sales.Count + 1, _customer, _product, count, Total));
        _stock[_product] -= count;
        _quantity = 1;
    }
}
