using Omni.Blazor.Spreadsheet;

namespace Forneria.Demo.Pages.Pages.Showcase.Data;

public partial class SpreadsheetPage
{
    private readonly Workbook _book = new();

    protected override void OnInitialized()
    {
        var sheet = _book.Add("Orçamento", 1000, 100);
        sheet.Apply([(new(0, 0), "Produto"), (new(0, 1), "Quantidade"), (new(0, 2), "Preço"),
            (new(0, 3), "Total"), (new(1, 0), "Farinha"), (new(1, 1), "12"),
            (new(1, 2), "4.50"), (new(1, 3), "=ROUND(B2*C2,2)"), (new(5, 3), "=SUM(D2:D5)")]);
        for (int c = 0; c < 4; c++) sheet.Protect(new(0, c));
        sheet.Format(new(1, 3), "C2");
        sheet.Format(new(5, 3), "C2");
        _book.Add("Simulação");
    }
}
