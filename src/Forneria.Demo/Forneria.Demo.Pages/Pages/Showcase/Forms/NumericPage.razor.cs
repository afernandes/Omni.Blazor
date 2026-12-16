namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

public partial class NumericPage
{
    private int? _quantidade;
    private int iv = 1;
    private decimal? dv;
    private double? db;
    private decimal amount2;
    private decimal amount3;
    private decimal amount4;
    private decimal? preco = 42.90m;
    private int qtd = 1;
    private decimal? pct = 18m;
    private int ns1;
    private decimal? ns2;
    private int ns3;
    private bool _interactiveReady;

    protected override void OnAfterRender(bool firstRender)
    {
        if (!firstRender) return;

        _interactiveReady = true;
        StateHasChanged();
    }
}
