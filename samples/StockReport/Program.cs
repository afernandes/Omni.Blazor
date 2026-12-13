using System.Globalization;
using Reporting.CodeFirst;
using Reporting.Layout;

if (args.Length != 2 || !File.Exists(args[0]) || new FileInfo(args[0]).Length > 65536 ||
    !OmniReportSource.Supports(Path.GetExtension(args[1])) || File.Exists(args[1]))
{
    Console.Error.WriteLine("Informe o TSV exportado e um novo arquivo PDF, HTML, XLSX ou CSV.");
    return 1;
}

var lines = File.ReadAllLines(args[0]);
if (lines.Length != 121 || lines[0] != "Produto\tTotal")
{
    Console.Error.WriteLine("Esperados o cabeçalho e os 120 produtos do planejamento.");
    return 2;
}

var rows = new List<Estoque>();
for (int i = 1; i < lines.Length; i++)
{
    var cells = lines[i].Split('\t');
    if (cells.Length != 2 || cells[0] != $"Produto {i:000}" ||
        !int.TryParse(cells[1], NumberStyles.None, CultureInfo.InvariantCulture, out int total) ||
        total > 98 * 999999)
    {
        Console.Error.WriteLine($"Produto ou quantidade inválida na linha {i + 1}.");
        return 2;
    }
    rows.Add(new Estoque(cells[0], total));
}

var report = ReportBuilder.Create("Estoque")
    .Page(p => p.A4().Portrait().Margins(20))
    .DataSource("Estoque", rows)
    .DetailDataSet("Estoque")
    .ReportHeader(h => h.Height(15)
        .Text("Estoque por produto · 98 lojas").At(0, 0).Size(170, 12).Center().Bold().Font("Arial", 16))
    .Detail(d => d.Height(7)
        .Text("{Fields.Produto}").At(0, 0).Size(100, 6)
        .Text("{Fields.Total}").At(110, 0).Size(60, 6).AlignRight())
    .ReportFooter(f => f.Height(10)
        .Text("Total: {Sum(Fields.Total)}").At(0, 2).Size(170, 6).AlignRight().Bold())
    .Build();

var rendered = await report.PaginateAsync();
var source = new OmniReportSource(rendered);
await using var file = await source.ExportAsync(Path.GetExtension(args[1])[1..], CancellationToken.None);
await using var output = new FileStream(args[1], FileMode.CreateNew, FileAccess.Write);
await file.CopyToAsync(output);
return 0;
