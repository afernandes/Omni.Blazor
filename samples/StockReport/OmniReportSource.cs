using Omni.Blazor.Reporting;
using Reporting.Layout;
using Reporting.Layout.Primitives;
using Reporting.Output.Csv;
using Reporting.Output.Excel;
using Reporting.Output.Html;
using Reporting.Output.Pdf;

public sealed class OmniReportSource(RenderedReport report) : IReportSource
{
    private static readonly string[] Extensions = ["PDF", "CSV", "HTML", "XLSX"];
    public string Title => report.Name;
    public int PageCount => report.PageCount;
    public IReadOnlyList<string> Formats => Array.AsReadOnly(Extensions);
    public static bool Supports(string extension) => Extensions.Contains(extension.TrimStart('.'), StringComparer.OrdinalIgnoreCase);

    public ValueTask<IReadOnlyList<string>> PageAsync(int number, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (number < 1 || number > PageCount) throw new ArgumentOutOfRangeException(nameof(number));
        return ValueTask.FromResult<IReadOnlyList<string>>(report.Pages[number - 1].Primitives
            .OfType<DrawTextPrimitive>().Select(p => p.Text).ToArray());
    }

    public async ValueTask<Stream> ExportAsync(string format, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var stream = new MemoryStream();
        try
        {
            await (format.ToUpperInvariant() switch
            {
                "CSV" => new CsvExporter().ExportAsync(report, stream, token),
                "HTML" => new SvgHtmlExporter().ExportAsync(report, stream, token),
                "XLSX" => new ExcelExporter().ExportAsync(report, stream, token),
                "PDF" => new SkiaPdfExporter().ExportAsync(report, stream, token),
                _ => throw new ArgumentOutOfRangeException(nameof(format))
            });
            stream.Position = 0;
            return stream;
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }
}
