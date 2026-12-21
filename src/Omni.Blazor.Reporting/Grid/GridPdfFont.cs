using System.Text;
using SixLabors.Fonts;
using SixLabors.Fonts.Unicode;

namespace Omni.Blazor.Reporting;

internal sealed class GridPdfFont
{
    private readonly Font _font;
    private readonly Dictionary<ushort, Rune> _characters = new();
    internal byte[] Bytes { get; }
    internal int Width { get; }

    internal GridPdfFont(ReadOnlyMemory<byte> source)
    {
        if (source.Length > 16 * 1024 * 1024 || !source.Span.StartsWith(new byte[] { 0, 1, 0, 0 }))
            throw new ArgumentException("Supply a TrueType font up to 16 MiB.", nameof(source));
        Bytes = source.ToArray();
        using var stream = new MemoryStream(Bytes, writable: false);
        _font = new FontCollection().Add(stream).CreateFont(10);
        Width = Advance(GetGlyph(new Rune('0')));
        if (Width is < 1 or > 666) throw new ArgumentException("Font is too wide for the report grid.");
    }

    private int Advance(GlyphMetrics glyph) => (int)Math.Round(glyph.AdvanceWidth * 1000m / _font.FontMetrics.UnitsPerEm);

    private GlyphMetrics GetGlyph(Rune rune)
    {
        if (!_font.TryGetGlyphs(new CodePoint(rune.Value), out var glyphs) ||
            glyphs.Count != 1 || glyphs[0].GlyphMetrics.GlyphId == 0)
            throw new ArgumentException($"Missing glyph U+{rune.Value:X4}.");
        return glyphs[0].GlyphMetrics;
    }

    internal string Encode(string text)
    {
        var hex = new StringBuilder();
        foreach (var rune in text.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ').EnumerateRunes())
        {
            var glyph = GetGlyph(rune);
            if (Advance(glyph) != Width)
                throw new ArgumentException("A monospaced font is required.");
            if (_characters.TryGetValue(glyph.GlyphId, out var existing) && existing != rune)
                throw new ArgumentException("Font maps distinct characters to the same glyph.");
            _characters[glyph.GlyphId] = rune;
            hex.Append(glyph.GlyphId.ToString("X4"));
        }
        return hex.ToString();
    }

    internal string Map()
    {
        var map = new StringBuilder("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n" +
            "/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n" +
            "/CMapName /OmniUnicode def\n/CMapType 2 def\n1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
        foreach (var block in _characters.Chunk(100))
        {
            map.Append(FormattableString.Invariant($"{block.Length} beginbfchar\n"));
            foreach (var (id, rune) in block)
                map.Append($"<{id:X4}> <{Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(rune.ToString()))}>\n");
            map.Append("endbfchar\n");
        }
        return map.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n").ToString();
    }
}
