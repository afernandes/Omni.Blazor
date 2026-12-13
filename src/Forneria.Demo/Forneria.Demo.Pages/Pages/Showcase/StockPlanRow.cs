namespace Forneria.Demo.Pages.Pages.Showcase;

internal sealed class StockPlanRow(int number)
{
    public const int Stores = 98;
    private readonly int[] _amounts = Enumerable.Range(0, Stores).Select(i => (number + i) % 50).ToArray();
    public string Name => $"Produto {number:000}";
    public int this[int store] => _amounts[store];
    public int EmptyStores => _amounts.Count(amount => amount == 0);
    public int Total => _amounts.Sum();

    public void SetQuantity(int store, int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 999999);
        _amounts[store] = value;
    }
}
