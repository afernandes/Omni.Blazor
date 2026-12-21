using System.Xml;
using System.Xml.Linq;

namespace Omni.Blazor.Spreadsheet;

public static partial class WorkbookExchange
{
    private static readonly string[] Formats = ["G", "N2", "C2", "P2", "N0", "P0", "F2", "D"];
    private static readonly int[] FormatIds = [0, 4, 7, 10, 3, 9, 2, 14];

    private static XElement SheetStyles() => new(Main + "styleSheet",
        new XElement(Main + "fonts", new XElement(Main + "font")),
        new XElement(Main + "fills", new[] { "none", "gray125" }.Select(pattern =>
            new XElement(Main + "fill", new XElement(Main + "patternFill", new XAttribute("patternType", pattern))))),
        new XElement(Main + "borders", new XElement(Main + "border")),
        new XElement(Main + "cellStyleXfs", new XElement(Main + "xf", new XAttribute("numFmtId", 0))),
        new XElement(Main + "cellXfs", FormatIds.Select(id =>
            new XElement(Main + "xf", new XAttribute("numFmtId", id), new XAttribute("xfId", 0),
                new XAttribute("applyNumberFormat", 1)))),
        new XElement(Main + "cellStyles", new XElement(Main + "cellStyle",
            new XAttribute("name", "Normal"), new XAttribute("xfId", 0), new XAttribute("builtinId", 0))));

    private static void WriteLayout(XmlWriter writer, Worksheet sheet)
    {
        new XElement(Main + "dimension", new XAttribute("ref",
            $"A1:{new CellAddress(sheet.Rows - 1, sheet.Columns - 1)}")).WriteTo(writer);
        new XElement(Main + "sheetFormatPr", new XAttribute("defaultRowHeight", sheet.RowHeight * .75m),
            new XAttribute("customHeight", 1)).WriteTo(writer);
        var columns = new XElement(Main + "cols", sheet.Widths.Select(pair =>
            new XElement(Main + "col", new XAttribute("min", pair.Key + 1), new XAttribute("max", pair.Key + 1),
                new XAttribute("width", (pair.Value - 5) / 7m), new XAttribute("customWidth", 1))));
        if (columns.HasElements) columns.WriteTo(writer);
    }

    private static void WriteMerges(XmlWriter writer, Worksheet sheet)
    {
        var merges = new XElement(Main + "mergeCells", sheet.Merges.Select(pair =>
            new XElement(Main + "mergeCell", new XAttribute("ref",
                $"{pair.Key}:{new CellAddress(pair.Key.Row, pair.Key.Column + pair.Value - 1)}"))));
        if (merges.HasElements) merges.WriteTo(writer);
    }

    private static void RestoreSheet(Workbook book, string name, XElement document,
        Dictionary<CellAddress, string> cells, Dictionary<CellAddress, string> formats)
    {
        var last = CellAddress.Parse(((string?)document.Element(Main + "dimension")?.Attribute("ref") ?? "A1").Split(':')[^1]);
        int rows = Math.Max(last.Row + 1, cells.Keys.Select(a => a.Row + 1).DefaultIfEmpty(1).Max());
        int columns = Math.Max(last.Column + 1, cells.Keys.Select(a => a.Column + 1).DefaultIfEmpty(1).Max());
        var merges = new List<(CellAddress Start, int Width)>();
        int remaining = 10000;
        foreach (var entry in document.Element(Main + "mergeCells")?.Elements(Main + "mergeCell") ?? [])
        {
            var parts = ((string?)entry.Attribute("ref") ?? "").Split(':');
            if (parts.Length != 2) throw new InvalidDataException();
            var start = CellAddress.Parse(parts[0]);
            var end = CellAddress.Parse(parts[1]);
            if (start.Row != end.Row) continue;
            int width = end.Column - start.Column + 1;
            if (width < 2 || width > remaining) throw new InvalidDataException();
            remaining -= width;
            merges.Add((start, width));
            columns = Math.Max(columns, end.Column + 1);
            rows = Math.Max(rows, end.Row + 1);
        }

        if (rows > 1048576 || columns > 16384) throw new InvalidDataException();
        var sheet = book.Add(name, rows, columns);
        foreach (var batch in cells.Chunk(Worksheet.MaxBatchCells))
            sheet.Apply(batch.Select(p => (p.Key, p.Value)));
        foreach (var (address, format) in formats) sheet.Format(address, format);
        foreach (var (start, width) in merges) sheet.Merge(start, width);
        if ((decimal?)document.Element(Main + "sheetFormatPr")?.Attribute("defaultRowHeight") is > 0 and var height)
            sheet.ResizeRows((int)Math.Round(Math.Clamp(height, 24m, 180m) / .75m));

        foreach (var col in document.Element(Main + "cols")?.Elements(Main + "col") ?? [])
        {
            int index = (int?)col.Attribute("min") ?? 0;
            if (index < 1 || index > columns || index != (int?)col.Attribute("max")) continue;
            if ((decimal?)col.Attribute("width") is > 0 and var width)
                sheet.ResizeColumn(index - 1, (int)Math.Round(Math.Clamp(Math.Min(width, 103m) * 7m + 5m, 48m, 720m)));
        }
        sheet.AcceptImport();
    }
}
