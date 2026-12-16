namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

public partial class MetricsScreen
{
    private const int Goal = 30;
    private static readonly int[] Orders = [20, 25, 30, 35, 40, 50, 10, 18, 24, 30, 45, 53, 36, 14];
    private int _days = 7;
    private IEnumerable<int> Series => Orders.TakeLast(_days);
    private int Total => Series.Sum();

    private static readonly Dictionary<int, string> DaysOptions = new()
    {
        [7] = "Últimos 7 dias",
        [14] = "Últimos 14 dias",
    };
}
