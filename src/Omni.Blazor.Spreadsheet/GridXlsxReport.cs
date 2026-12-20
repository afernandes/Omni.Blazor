using System.Xml.Linq;

namespace Omni.Blazor.Spreadsheet;

internal sealed class GridXlsxReport
{
    private readonly int[] _groups;
    private readonly HashSet<int> _sums;
    private readonly Dictionary<int, int> _formats = [];
    private readonly XElement _styles;
    private readonly int _label;
    private readonly GridXlsxOptions _options;
    private bool _summary;

    internal int Outline { get; private set; }

    internal GridXlsxReport(GridXlsxOptions options, int width)
    {
        _options = options;
        _groups = options.GroupColumn is int single ? [single] : options.GroupColumns.ToArray();
        _sums = options.SumColumns.ToHashSet();
        if ((options.GroupColumn.HasValue && options.GroupColumns.Count > 0) ||
            _groups.Length > 7 || _groups.Distinct().Count() != _groups.Length ||
            _groups.Any(i => i < 0 || i >= width || _sums.Contains(i)) || _sums.Any(i => i < 0 || i >= width))
            throw new ArgumentException("Invalid grouping or sum columns.", nameof(options));
        _label = _groups.Length > 0 ? _groups[0] : Enumerable.Range(0, width).Except(_sums).FirstOrDefault(-1);
        _styles = CreateStyles();
        var ns = _styles.Name.Namespace;
        var formats = _styles.Element(ns + "numFmts")!;
        var styles = _styles.Element(ns + "cellXfs")!;
        var codes = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (column, code) in options.NumberFormats)
        {
            if (column < 0 || column >= width || string.IsNullOrWhiteSpace(code) || code.Length > 255 || code.Any(char.IsControl))
                throw new ArgumentException("Invalid number format.", nameof(options));
            if (!codes.TryGetValue(code, out var style))
            {
                if (codes.Count >= 128) throw new ArgumentException("Too many number formats.", nameof(options));
                var id = 165 + codes.Count;
                style = 5 + codes.Count * 2;
                codes.Add(code, style);
                formats.Add(new XElement(ns + "numFmt", new XAttribute("numFmtId", id), new XAttribute("formatCode", code)));
                foreach (var index in new[] { 2, 4 })
                {
                    var copy = new XElement(styles.Elements().ElementAt(index));
                    copy.SetAttributeValue("numFmtId", id);
                    styles.Add(copy);
                }
            }
            _formats.Add(column, style);
        }
        formats.SetAttributeValue("count", 1 + codes.Count);
        styles.SetAttributeValue("count", 5 + codes.Count * 2);
        _styles.Descendants(ns + "fgColor").Single().SetAttributeValue("rgb", Color(options.HeaderBackground));
        _styles.Descendants(ns + "color").Single().SetAttributeValue("rgb", Color(options.HeaderForeground));
    }

    private static string Color(string rgb) => rgb is { Length: 6 } && rgb.All(Uri.IsHexDigit)
        ? "FF" + rgb : throw new ArgumentException("Expected six RGB digits.", nameof(rgb));

    internal XElement Styles => _styles;

    internal int Style(CellAddress address, object value)
    {
        if (address.Row == 0) return 1;
        bool bold = _summary && _options.BoldTotals;
        if (value is not decimal) return bold ? 3 : 0;
        return _formats.TryGetValue(address.Column, out int style) ? style + (bold ? 1 : 0) : bold ? 4 : 2;
    }

    internal IEnumerable<(CellAddress, object?)> Cells(IReadOnlyList<object?[]> table, CancellationToken token)
    {
        int width = table[0].Length;
        int index = 0;
        for (int i = 0; i < width; i++) yield return (new(index, i), table[0][i]);
        foreach (var cell in Level(table.Skip(1), 0, _options.TotalLabel)) yield return cell;

        IEnumerable<(CellAddress, object?)> Level(IEnumerable<object?[]> rows, int depth, string label)
        {
            token.ThrowIfCancellationRequested();
            var totals = new decimal[width];
            if (depth < _groups.Length)
            {
                foreach (var group in rows.GroupBy(row => row[_groups[depth]]))
                {
                    foreach (var cell in Level(group, depth + 1, $"{_options.SubtotalLabel} {group.Key}"))
                        yield return cell;
                }
            }
            foreach (var row in rows)
            {
                token.ThrowIfCancellationRequested();
                if (depth == _groups.Length)
                {
                    Outline = depth;
                    _summary = false;
                    index++;
                    for (int i = 0; i < width; i++)
                        yield return (new(index, i), GridWorkbookExtensions.CellValue(row[i]));
                }
                foreach (var i in _sums)
                {
                    if (row[i] is null) continue;
                    if (GridWorkbookExtensions.CellValue(row[i]) is not decimal value)
                        throw new InvalidOperationException("Only numeric values can be summed.");
                    totals[i] += value;
                }
            }
            if (depth == 0 && _sums.Count == 0) yield break;
            Outline = Math.Max(0, depth - 1);
            _summary = true;
            index++;
            var labelColumn = depth == 0 ? _label : _groups[depth - 1];
            for (var i = 0; i < width; i++)
            {
                if (i == labelColumn) yield return (new(index, i), label);
                else if (_sums.Contains(i)) yield return (new(index, i), totals[i]);
            }
        }
    }

    private static XElement CreateStyles() => XElement.Parse("""
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <numFmts count="1"><numFmt numFmtId="164" formatCode="#,##0.00############"/></numFmts>
          <fonts count="3"><font/><font><b/><color rgb="FFFFFFFF"/></font><font><b/></font></fonts>
          <fills count="3">
            <fill><patternFill patternType="none"/></fill>
            <fill><patternFill patternType="gray125"/></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FF234568"/></patternFill></fill>
          </fills>
          <borders count="1"><border/></borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="5">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
            <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFill="1" applyFont="1"/>
            <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
            <xf numFmtId="0" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1"/>
            <xf numFmtId="164" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1" applyNumberFormat="1"/>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """);
}
