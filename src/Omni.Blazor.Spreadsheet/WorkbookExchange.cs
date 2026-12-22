using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;

namespace Omni.Blazor.Spreadsheet;

/// <summary>Values by default. Formula exchange requires explicit opt-in and the local formula grammar.</summary>
public static partial class WorkbookExchange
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

    public static void WriteXlsx(Workbook book, Stream destination) => WriteXlsx(book, destination, false);

    /// <summary>Optionally include supported formulas in addition to their cached values.</summary>
    public static void WriteXlsx(Workbook book, Stream destination, bool preserveFormulas)
    {
        if (book.Sheets.Count == 0) throw new InvalidDataException();
        WriteSheets(book.Sheets.Select(sheet => (sheet.Name,
            sheet.Used.OrderBy(a => a.Row).ThenBy(a => a.Column).Select(address => (address, (object?)sheet.Value(address))))), destination, workbook: book, preserveFormulas: preserveFormulas);
    }

    private static XElement Link(int i, string type, string target) => new(Relations + "Relationship",
        new XAttribute("Id", $"rId{i}"), new XAttribute("Type", $"{Office}/{type}"), new XAttribute("Target", target));
    private static XElement Override(string path, string type) => new(Types + "Override", new XAttribute("PartName", path),
        new XAttribute("ContentType", Media + type + "+xml"));

    internal static void WriteSheets(IEnumerable<(string Name, IEnumerable<(CellAddress Address, object? Value)> Cells)> source, Stream destination, GridXlsxReport? report = null, Workbook? workbook = null, bool preserveFormulas = false)
    {
        using var zip = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true);
        void Part(string key, XElement element)
        {
            using var entry = zip.CreateEntry(key).Open();
            element.Save(entry, SaveOptions.DisableFormatting);
        }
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
            using var entry = zip.CreateEntry("xl/" + path).Open();
            WriteRows(entry, sheet.Cells, report, workbook?.Sheets[id - 1], preserveFormulas);
        }
        if (report is not null || workbook is not null)
        {
            relationships.Add(Link(id + 1, "styles", "styles.xml"));
            types.Add(Override("/xl/styles.xml", "styles"));
            Part("xl/styles.xml", report?.Styles ?? SheetStyles());
        }
        Part("[Content_Types].xml", types);
        Part("xl/_rels/workbook.xml.rels", relationships);
        Part("xl/workbook.xml", new XElement(Main + "workbook", new XAttribute(XNamespace.Xmlns + "r", Office), sheets));
    }

    // Both sources yield row-major cells. Avoid sorting grid data again and retaining
    // the full worksheet XML alongside the typed export snapshot.
    private static void WriteRows(Stream destination, IEnumerable<(CellAddress Address, object? Value)> cells, GridXlsxReport? report, Worksheet? sheet, bool preserveFormulas)
    {
        using var xml = XmlWriter.Create(destination, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
        string ns = Main.NamespaceName;
        xml.WriteStartElement("worksheet", ns);
        if (sheet is not null) WriteLayout(xml, sheet);
        xml.WriteStartElement("sheetData", ns);
        int current = -1;
        foreach (var (address, value) in cells)
        {
            if (value is null) continue;
            if (address.Row != current)
            {
                if (current >= 0) xml.WriteEndElement();
                current = address.Row;
                xml.WriteStartElement("row", ns);
                xml.WriteAttributeString("r", XmlConvert.ToString(current + 1));
                if (report is { Outline: > 0 }) xml.WriteAttributeString("outlineLevel", XmlConvert.ToString(report.Outline));
            }
            xml.WriteStartElement("c", ns);
            xml.WriteAttributeString("r", address.ToString());
            if (report is not null) xml.WriteAttributeString("s", XmlConvert.ToString(report.Style(address, value)));
            if (sheet is not null && Array.IndexOf(Formats, sheet.GetFormat(address)) is > 0 and var style)
                xml.WriteAttributeString("s", XmlConvert.ToString(style));
            var raw = preserveFormulas ? sheet?.Raw(address) : null;
            if (raw is not null && Formula.CanExchange(raw))
            {
                if (value is string) xml.WriteAttributeString("t", "str");
                else if (value is bool) xml.WriteAttributeString("t", "b");
                else if (value is DateOnly) xml.WriteAttributeString("t", "d");
                xml.WriteElementString("f", ns, raw[1..]);
                xml.WriteElementString("v", ns, value switch
                {
                    bool result => result ? "1" : "0",
                    DateOnly date => date.ToString("O", CultureInfo.InvariantCulture),
                    _ => Convert.ToString(value, CultureInfo.InvariantCulture)
                });
                xml.WriteEndElement();
                continue;
            }
            WriteValue(xml, ns, value);
            xml.WriteEndElement();
        }
        if (current >= 0) xml.WriteEndElement();
        xml.WriteEndElement();
        if (sheet is not null) WriteMerges(xml, sheet);
        xml.WriteEndElement();
    }

    private static void WriteValue(XmlWriter xml, string ns, object value)
    {
        switch (value)
        {
            case decimal number:
                xml.WriteElementString("v", ns, XmlConvert.ToString(number));
                break;
            case bool flag:
                xml.WriteAttributeString("t", "b");
                xml.WriteElementString("v", ns, flag ? "1" : "0");
                break;
            case DateTime or DateOnly or DateTimeOffset:
                xml.WriteAttributeString("t", "d");
                xml.WriteElementString("v", ns, ((IFormattable)value).ToString("O", CultureInfo.InvariantCulture));
                break;
            default:
                xml.WriteAttributeString("t", "inlineStr");
                xml.WriteStartElement("is", ns);
                xml.WriteStartElement("t", ns);
                xml.WriteAttributeString("xml", "space", XNamespace.Xml.NamespaceName, "preserve");
                xml.WriteString(value.ToString());
                xml.WriteEndElement();
                xml.WriteEndElement();
                break;
        }
    }

    public static Workbook ReadXlsx(Stream source) => ReadXlsx(source, false);

    /// <summary>Restore only normal, supported formulas. Other cells keep their cached values.</summary>
    public static Workbook ReadXlsx(Stream source, bool preserveFormulas)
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
        var styles = zip.GetEntry("xl/styles.xml") is null ? [] :
            Part("xl/styles.xml").Element(Main + "cellXfs")?.Elements(Main + "xf")
                .Select(x => Array.IndexOf(FormatIds, (int?)x.Attribute("numFmtId") ?? 0)).ToArray() ?? [];
        var workbook = Part("xl/workbook.xml");
        bool uses1904 = (bool?)workbook.Element(Main + "workbookPr")?.Attribute("date1904") ?? false;
        var result = new Workbook();
        foreach (var sheet in workbook.Descendants(Main + "sheet"))
        {
            var target = paths[(string)sheet.Attribute(Office + "id")!];
            var path = target.StartsWith('/') ? target[1..] : "xl/" + target;
            if (!path.StartsWith("xl/worksheets/", StringComparison.Ordinal) || path.Contains("..")) throw new InvalidDataException();
            var cells = new Dictionary<CellAddress, string>();
            var document = Part(path);
            var formats = new Dictionary<CellAddress, string>();
            foreach (var cell in document.Descendants(Main + "c"))
            {
                if (cells.Count >= Worksheet.MaxStoredCells) throw new InvalidDataException();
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
                int style = (int?)cell.Attribute("s") ?? 0;
                if ((uint)style < styles.Length && styles[style] > 0) formats[a] = Formats[styles[style]];
                if ((string?)cell.Attribute("t") == "d" && DateOnly.TryParseExact(value, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) formats[a] = "D";
                if (formats.GetValueOrDefault(a) == "D" && (string?)cell.Attribute("t") is null or "n")
                    value = SerialDate(value, uses1904);
                var formula = cell.Element(Main + "f");
                string raw = preserveFormulas && formula is { HasAttributes: false } &&
                    Formula.CanExchange("=" + formula.Value) ? "=" + formula.Value : Literal(value);
                if (!cells.TryAdd(a, raw)) throw new InvalidDataException();
            }
            RestoreSheet(result, (string)sheet.Attribute("name")!, document, cells, formats);
        }
        if (result.Sheets.Count == 0) throw new InvalidDataException();
        return result;
    }

    private static string SerialDate(string value, bool uses1904)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int days)) return value;
        if (!uses1904 && days == 60) return value;
        var epoch = uses1904 ? new DateOnly(1904, 1, 1) : new DateOnly(1899, 12, days < 60 ? 31 : 30);
        if (days > DateOnly.MaxValue.DayNumber - epoch.DayNumber) return value;
        return epoch.AddDays(days).ToString("O", CultureInfo.InvariantCulture);
    }
}
