using System.Globalization;

namespace Forneria.Demo.Pages.Pages.PdvFeature.Components;

public partial class PdvModeDetails
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private bool ComplementVisible { get; set; }

    protected override void OnInitialized()
    {
        ComplementVisible = !string.IsNullOrWhiteSpace(Order.ModeDetails.Complement);
        Order.OnChange += Refresh;
    }

    private static string FormatHood(DeliveryHood hood) =>
        $"{hood.Name} · {hood.Fee.ToString("C", PtBr)} · {hood.EtaMin} min";

    private void ToggleComplement() => ComplementVisible = !ComplementVisible;

    private void Refresh()
    {
        if (Order.Mode != OrderMode.Delivery)
            ComplementVisible = false;
        StateHasChanged();
    }

    public void Dispose() => Order.OnChange -= Refresh;
}
