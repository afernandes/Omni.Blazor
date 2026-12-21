using System.Globalization;
using System.Text;

namespace Omni.Blazor.Reporting;

internal static class GridPdfWriter
{
    private static readonly Encoding Western = CodePagesEncodingProvider.Instance.GetEncoding(
        1252, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)!;

    // Hex literals isolate text from PDF operators, including parentheses and backslashes.
    internal static string Encode(string value) => Convert.ToHexString(Western.GetBytes(
        value.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ')));

    internal static MemoryStream Write(IReadOnlyList<string> pages, GridPdfFont? embedded, CancellationToken token)
    {
        var output = new MemoryStream();
        var offsets = new List<long>();
        void Append(string text) => output.Write(Encoding.ASCII.GetBytes(text));
        void Object(string body)
        {
            offsets.Add(output.Position);
            Append(FormattableString.Invariant($"{offsets.Count} 0 obj\n{body}\nendobj\n"));
        }
        try
        {
            Append("%PDF-1.4\n");
            Object("<< /Type /Catalog /Pages 2 0 R >>");
            var children = string.Join(" ", Enumerable.Range(0, pages.Count).Select(i => FormattableString.Invariant($"{5 + i * 2} 0 R")));
            Object(FormattableString.Invariant($"<< /Type /Pages /Count {pages.Count} /Kids [{children}] >>"));
            int cid = 5 + pages.Count * 2;
            foreach (string font in new[] { "Courier", "Courier-Bold" })
                Object(embedded is null
                    ? $"<< /Type /Font /Subtype /Type1 /BaseFont /{font} /Encoding /WinAnsiEncoding >>"
                    : FormattableString.Invariant($"<< /Type /Font /Subtype /Type0 /BaseFont /OmniMono /Encoding /Identity-H /DescendantFonts [{cid} 0 R] /ToUnicode {cid + 3} 0 R >>"));
            foreach (string page in pages)
            {
                token.ThrowIfCancellationRequested();
                Object(FormattableString.Invariant($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {offsets.Count + 2} 0 R >>"));
                Object(FormattableString.Invariant($"<< /Length {page.Length} >>\nstream\n{page}endstream"));
            }
            if (embedded is not null)
            {
                Object(FormattableString.Invariant($"<< /Type /Font /Subtype /CIDFontType2 /BaseFont /OmniMono /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /CIDToGIDMap /Identity /DW {embedded.Width} /FontDescriptor {cid + 1} 0 R >>"));
                Object(FormattableString.Invariant($"<< /Type /FontDescriptor /FontName /OmniMono /Flags 33 /FontBBox [-1000 -500 1500 1500] /ItalicAngle 0 /Ascent 950 /Descent -250 /CapHeight 700 /StemV 80 /FontFile2 {cid + 2} 0 R >>"));
                offsets.Add(output.Position);
                Append(FormattableString.Invariant($"{cid + 2} 0 obj\n<< /Length {embedded.Bytes.Length} /Length1 {embedded.Bytes.Length} >>\nstream\n"));
                output.Write(embedded.Bytes);
                Append("\nendstream\nendobj\n");
                var map = embedded.Map();
                Object(FormattableString.Invariant($"<< /Length {map.Length} >>\nstream\n{map}endstream"));
            }
            var start = output.Position;
            Append(FormattableString.Invariant($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n"));
            foreach (var offset in offsets) Append(offset.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
            Append(FormattableString.Invariant($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{start}\n%%EOF\n"));
            output.Position = 0;
            return output;
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }
}
