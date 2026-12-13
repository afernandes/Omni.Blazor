using Omni.Blazor.Reporting;

namespace Forneria.Demo.Pages.Pages.Showcase.Data;

internal sealed class SalesReport : IReportSource
{
    public string Title => "Vendas por produto";
    public int PageCount => 4;
    public IReadOnlyList<string> Formats => ["CSV"];
    private static string Row(int n) => $"Produto {n:00};{n * 4}";

    public ValueTask<IReadOnlyList<string>> PageAsync(int number, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<string>>(Enumerable.Range(1 + (number - 1) * 10, 10).Select(Row).ToArray());
    }

    public ValueTask<Stream> ExportAsync(string format, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var text = string.Join("\r\n", Enumerable.Range(1, 40).Select(Row).Prepend("Produto;Quantidade"));
        return ValueTask.FromResult<Stream>(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text)));
    }
}
