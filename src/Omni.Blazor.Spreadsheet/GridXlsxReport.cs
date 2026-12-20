using System.Xml.Linq;

namespace Omni.Blazor.Spreadsheet;

internal sealed class GridXlsxReport
{
    private readonly HashSet<int> _totals = [];
    private readonly int? _group;
    private readonly HashSet<int> _sums;
    private readonly int _label;
    private readonly GridXlsxOptions _options;

    internal GridXlsxReport(GridXlsxOptions options, int width)
    {
        _options = options;
        _group = options.GroupColumn;
        _sums = options.SumColumns.ToHashSet();
        if (_group < 0 || _group >= width || _sums.Any(i => i < 0 || i >= width || i == _group))
            throw new ArgumentException("Invalid grouping or sum columns.", nameof(options));
        _label = _group ?? Enumerable.Range(0, width).Except(_sums).FirstOrDefault(-1);
    }

    internal bool IsDetail(int row) => _group.HasValue && row > 0 && !_totals.Contains(row);

    internal int Style(CellAddress address, object value) => address.Row == 0 ? 1 :
        _totals.Contains(address.Row) ? value is decimal ? 4 : 3 : value is decimal ? 2 : 0;

    internal IEnumerable<(CellAddress, object?)> Cells(IReadOnlyList<object?[]> table, CancellationToken token)
    {
        int width = table[0].Length;
        int index = 0;
        var grand = new decimal[width];
        IEnumerable<(CellAddress, object?)> Summary(decimal[] values, string label)
        {
            _totals.Add(index);
            for (var i = 0; i < width; i++)
            {
                if (i == _label) yield return (new(index, i), label);
                else if (_sums.Contains(i)) yield return (new(index, i), values[i]);
            }
        }

        for (int i = 0; i < width; i++) yield return (new(index, i), table[0][i]);
        foreach (var group in table.Skip(1).GroupBy(row => _group is int key ? row[key] : null))
        {
            var subtotal = new decimal[width];
            foreach (var row in group)
            {
                token.ThrowIfCancellationRequested();
                index++;
                for (int i = 0; i < width; i++)
                    yield return (new(index, i), GridWorkbookExtensions.CellValue(row[i]));
                foreach (var i in _sums)
                {
                    if (row[i] is null) continue;
                    if (GridWorkbookExtensions.CellValue(row[i]) is not decimal value)
                        throw new InvalidOperationException("Only numeric values can be summed.");
                    subtotal[i] += value;
                    grand[i] += value;
                }
            }
            if (_group.HasValue)
            {
                index++;
                foreach (var cell in Summary(subtotal, $"{_options.SubtotalLabel} {group.Key}")) yield return cell;
            }
        }
        if (_sums.Count > 0)
        {
            index++;
            foreach (var cell in Summary(grand, _options.TotalLabel)) yield return cell;
        }
    }

    internal static XElement Styles() => XElement.Parse("""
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
