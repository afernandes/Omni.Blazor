using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Omni.Blazor.Spreadsheet;

public static partial class WorkbookExchange
{
    internal static async Task WriteRowsAsync(Stream destination, IAsyncEnumerable<object?[]> rows, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        await using var zip = await ZipArchive.CreateAsync(destination, ZipArchiveMode.Create, true, null, token);
        async Task PartAsync(string path, XElement content)
        {
            await using var entry = await zip.CreateEntry(path).OpenAsync(token);
            await content.SaveAsync(entry, SaveOptions.DisableFormatting, token);
        }

        const string sheet = "worksheets/sheet1.xml";
        await PartAsync("[Content_Types].xml", new XElement(Types + "Types",
            new XElement(Types + "Default", new XAttribute("Extension", "rels"),
                new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            Override("/xl/workbook.xml", "sheet.main"), Override("/xl/" + sheet, "worksheet")));
        await PartAsync("_rels/.rels", new XElement(Relations + "Relationships", Link(1, "officeDocument", "xl/workbook.xml")));
        await PartAsync("xl/_rels/workbook.xml.rels", new XElement(Relations + "Relationships", Link(1, "worksheet", sheet)));
        await PartAsync("xl/workbook.xml", new XElement(Main + "workbook", new XAttribute(XNamespace.Xmlns + "r", Office),
            new XElement(Main + "sheets", new XElement(Main + "sheet", new XAttribute("name", "Data"),
                new XAttribute("sheetId", 1), new XAttribute(Office + "id", "rId1")))));

        await using var output = await zip.CreateEntry("xl/" + sheet).OpenAsync(token);
        string ns = Main.NamespaceName;
        await output.WriteAsync(Encoding.UTF8.GetBytes($"<worksheet xmlns=\"{ns}\"><sheetData>"), token);
        using var buffer = new MemoryStream();
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), OmitXmlDeclaration = true };
        int index = 0;
        await foreach (var row in rows.WithCancellation(token))
        {
            if (index >= 1_048_576 || row.Length > 16_384) throw new InvalidOperationException("XLSX dimensions exceeded.");
            buffer.SetLength(0);
            using (var xml = XmlWriter.Create(buffer, settings))
            {
                xml.WriteStartElement("row", ns);
                xml.WriteAttributeString("r", XmlConvert.ToString(index + 1));
                for (int i = 0; i < row.Length; i++)
                {
                    if (GridWorkbookExtensions.CellValue(row[i]) is not { } value) continue;
                    xml.WriteStartElement("c", ns);
                    xml.WriteAttributeString("r", new CellAddress(index, i).ToString());
                    WriteValue(xml, ns, value);
                    xml.WriteEndElement();
                }
                xml.WriteEndElement();
            }
            await output.WriteAsync(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), token);
            index++;
        }
        await output.WriteAsync("</sheetData></worksheet>"u8.ToArray(), token);
    }
}
