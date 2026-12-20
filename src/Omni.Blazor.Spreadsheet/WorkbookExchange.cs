using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;

namespace Omni.Blazor.Spreadsheet;

/// <summary>Data-only exchange. External formulas are never executed. Export uses calculated values.</summary>
public static class WorkbookExchange
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Office = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Relations = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Types = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const string Media = "application/vnd.openxmlformats-officedocument.spreadsheetml.";
    private const int Limit = 16 * 1024 * 1024;

    public static Worksheet FromCsv(string text, string name)
    {
        if (text.Length > Limit) throw new InvalidDataException();
        using var reader = new TextFieldParser(new StringReader(text)) { TrimWhiteSpace = false };
        reader.SetDelimiters(",");
        var cells = new List<(CellAddress, string)>();
        int row = 0, columns = 1;
        while (!reader.EndOfData)
        {
            var fields = reader.ReadFields()!;
            if (cells.Count + fields.Length > 10000) throw new InvalidDataException();
            for (int c = 0; c < fields.Length; c++) cells.Add((new(row, c), Literal(fields[c])));
            columns = Math.Max(columns, fields.Length);
            row++;
        }
        var sheet = new Worksheet(name, Math.Max(row, 1), columns);
        sheet.Apply(cells);
        return sheet;
    }

    private static string Literal(string value) => value.StartsWith('=') ? "'" + value : value;

    public static string ToCsv(Worksheet sheet)
    {
        int rows = sheet.Used.Select(a => a.Row + 1).DefaultIfEmpty().Max();
        int columns = sheet.Used.Select(a => a.Column + 1).DefaultIfEmpty().Max();
        if ((long)rows * columns > 1000000) throw new InvalidDataException();
        var result = new StringBuilder();
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                var address = new CellAddress(r, c);
                // Empty fields still occupy their position, but need no evaluation context.
                var value = sheet.Raw(address).Length == 0 ? "" : sheet.Value(address);
                var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                if (value is string && text.TrimStart() is ['=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠', ..])
                    text = "'" + text;
                if (c > 0) result.Append(',');
                result.Append('"').Append(text.Replace("\"", "\"\"")).Append('"');
                if (result.Length > Limit) throw new InvalidDataException();
            }
            result.Append("\r\n");
        }
        return result.ToString();
    }

    public static void WriteXlsx(Workbook book, Stream destination)
    {
        if (book.Sheets.Count == 0) throw new InvalidDataException();
        WriteSheets(book.Sheets.Select(sheet => (sheet.Name,
            sheet.Used.Select(address => (address, (object?)sheet.Value(address))))), destination);
    }

    internal static void WriteSheets(IEnumerable<(string Name, IEnumerable<(CellAddress Address, object? Value)> Cells)> source, Stream destination)
    {
        using var zip = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true);
        void Part(string key, XElement element)
        {
            using var entry = zip.CreateEntry(key).Open();
            element.Save(entry, SaveOptions.DisableFormatting);
        }
        XElement Link(int i, string type, string target) => new(Relations + "Relationship",
            new XAttribute("Id", $"rId{i}"), new XAttribute("Type", $"{Office}/{type}"), new XAttribute("Target", target));
        XElement Override(string path, string type) => new(Types + "Override", new XAttribute("PartName", path),
            new XAttribute("ContentType", Media + type + "+xml"));
        var types = new XElement(Types + "Types", new XElement(Types + "Default", new XAttribute("Extension", "rels"),
            new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            Override("/xl/workbook.xml", "sheet.main"));
        Part("_rels/.rels", new XElement(Relations + "Relationships", Link(1, "officeDocument", "xl/workbook.xml")));
        var relationships = new XElement(Relations + "Relationships");
        var sheets = new XElement(Main + "sheets");
        int id = 0;
        foreach (var sheet in source)
        {
            id++;
            var path = $"worksheets/sheet{id}.xml";
            types.Add(Override("/xl/" + path, "worksheet"));
            relationships.Add(Link(id, "worksheet", path));
            sheets.Add(new XElement(Main + "sheet", new XAttribute("name", sheet.Name),
                new XAttribute("sheetId", id), new XAttribute(Office + "id", $"rId{id}")));
            var data = new XElement(Main + "sheetData");
            foreach (var group in sheet.Cells.OrderBy(a => a.Address.Row).ThenBy(a => a.Address.Column).GroupBy(a => a.Address.Row))
            {
                var row = new XElement(Main + "row", new XAttribute("r", group.Key + 1));
                foreach (var (a, value) in group)
                {
                    var cell = new XElement(Main + "c", new XAttribute("r", a.ToString()));
                    if (value is null) continue;
                    if (value is decimal n) cell.Add(new XElement(Main + "v", n));
                    else if (value is DateTime or DateOnly or DateTimeOffset)
                        cell.Add(new XAttribute("t", "d"), new XElement(Main + "v", ((IFormattable)value).ToString("O", CultureInfo.InvariantCulture)));
                    else if (value is bool flag)
                        cell.Add(new XAttribute("t", "b"), new XElement(Main + "v", flag ? "1" : "0"));
                    else cell.Add(new XAttribute("t", "inlineStr"), new XElement(Main + "is",
                        new XElement(Main + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), value.ToString())));
                    row.Add(cell);
                }
                data.Add(row);
            }
            Part("xl/" + path, new XElement(Main + "worksheet", data));
        }
        Part("[Content_Types].xml", types);
        Part("xl/_rels/workbook.xml.rels", relationships);
        Part("xl/workbook.xml", new XElement(Main + "workbook", new XAttribute(XNamespace.Xmlns + "r", Office), sheets));
    }

    public static Workbook ReadXlsx(Stream source)
    {
        if (!source.CanSeek || source.Length > Limit) throw new InvalidDataException();
        using var zip = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);
        if (zip.Entries.Count > 512 || zip.Entries.Sum(e => e.Length) > Limit) throw new InvalidDataException();
        XElement Part(string name)
        {
            using var stream = (zip.GetEntry(name) ?? throw new InvalidDataException(name)).Open();
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = Limit
            });
            return XElement.Load(reader);
        }
        var paths = Part("xl/_rels/workbook.xml.rels").Elements(Relations + "Relationship")
            .Where(e => (string?)e.Attribute("Type") == $"{Office}/worksheet" && e.Attribute("TargetMode") is null)
            .ToDictionary(e => (string)e.Attribute("Id")!, e => (string)e.Attribute("Target")!);
        var strings = zip.GetEntry("xl/sharedStrings.xml") is null ? [] :
            Part("xl/sharedStrings.xml").Elements(Main + "si").Select(e => e.Value).ToArray();
        var result = new Workbook();
        foreach (var sheet in Part("xl/workbook.xml").Descendants(Main + "sheet"))
        {
            var target = paths[(string)sheet.Attribute(Office + "id")!];
            var path = target.StartsWith('/') ? target[1..] : "xl/" + target;
            if (!path.StartsWith("xl/worksheets/", StringComparison.Ordinal) || path.Contains("..")) throw new InvalidDataException();
            var cells = new Dictionary<CellAddress, string>();
            foreach (var cell in Part(path).Descendants(Main + "c"))
            {
                if (cells.Count >= 10000) throw new InvalidDataException();
                var a = CellAddress.Parse((string)cell.Attribute("r")!);
                var text = cell.Element(Main + "v")?.Value ?? "";
                var value = (string?)cell.Attribute("t") switch
                {
                    "s" when int.TryParse(text, out int i) && (uint)i < strings.Length => strings[i],
                    "s" => throw new InvalidDataException(),
                    "b" when text is "1" or "true" => bool.TrueString,
                    "b" when text is "0" or "false" => bool.FalseString,
                    "b" => throw new InvalidDataException(),
                    "inlineStr" => cell.Element(Main + "is")?.Value ?? "",
                    _ => text
                };
                cells.Add(a, Literal(value));
            }
            result.Add((string)sheet.Attribute("name")!, cells.Keys.Select(a => a.Row + 1).DefaultIfEmpty(1).Max(),
                cells.Keys.Select(a => a.Column + 1).DefaultIfEmpty(1).Max()).Apply(cells.Select(p => (p.Key, p.Value)));
        }
        if (result.Sheets.Count == 0) throw new InvalidDataException();
        return result;
    }
}
