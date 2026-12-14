using Omni.Blazor.Spreadsheet;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private Workbook? _book;

    private Workbook PreviewBook => _book ??= CreateWorkbook();

    private static Workbook CreateWorkbook()
    {
        var book = new Workbook();
        var sheet = book.Add("Estoque", 30, 5);
        sheet.Apply([(new(0, 0), "Produto"), (new(0, 1), "Entrada"), (new(0, 2), "Saída"),
            (new(0, 3), "Saldo"), (new(1, 0), "Farinha"), (new(1, 1), "18"),
            (new(1, 2), "6"), (new(1, 3), "=B2-C2")]);
        return book;
    }
}
