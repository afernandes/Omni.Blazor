using System.Globalization;
using System.Text;

namespace Omni.Blazor.Reporting;

internal sealed class GridPdfReport
{
    private readonly GridPdfOptions _options;
    private readonly HashSet<int> _sums;
    private readonly string[] _headers;
    private readonly int _width;
    private readonly int _label;
    private readonly List<string> _pages;
    private readonly GridPdfFont? _font;
    private readonly StringBuilder _page = new();
    private int _y;
    private int _size;
    private string? _group;

    internal GridPdfReport(GridPdfOptions options, object?[] headers, GridPdfFont? font, List<string> pages)
    {
        _pages = pages;
        _font = font;
        _options = options;
        _sums = options.SumColumns.ToHashSet();
        int count = headers.Length;
        if (count is < 1 or > 12 || options.GroupColumn is < 0 || options.GroupColumn >= count ||
            _sums.Contains(options.GroupColumn ?? -1) || _sums.Concat(options.Formats.Keys).Any(i => i < 0 || i >= count))
            throw new ArgumentException("Choose up to twelve columns and distinct valid group and total positions.");
        _label = options.GroupColumn ?? Enumerable.Range(0, count).Except(_sums).FirstOrDefault(-1);
        _headers = headers.Select(value => value?.ToString() ?? "").ToArray();
        _width = 770 / count;
    }

    internal void Render(IReadOnlyList<object?[]> table, ref int size, CancellationToken token)
    {
        _size = size;
        var grand = new decimal[_headers.Length];
        var index = 0;
        StartPage();
        foreach (var group in table.Skip(1).GroupBy(row => _options.GroupColumn is int key ? row[key] : null))
        {
            token.ThrowIfCancellationRequested();
            var subtotal = new decimal[grand.Length];
            if (_options.GroupColumn is int column)
            {
                _group = $"{_headers[column]}  /  {Format(column, group.Key)}";
                if (_y < 82 + Lines(_group, 120).Length * 18) StartPage();
                else Heading();
            }
            foreach (var row in group)
            {
                token.ThrowIfCancellationRequested();
                foreach (var i in _sums)
                {
                    if (row[i] is null) continue;
                    if (row[i] is not (sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal))
                        throw new InvalidOperationException("PDF sums require numeric values.");
                    var amount = Convert.ToDecimal(row[i], CultureInfo.InvariantCulture);
                    subtotal[i] += amount;
                    grand[i] += amount;
                }
                Row(row.Select((value, i) => Format(i, value)).ToArray(), index++ % 2 == 0 ? "1 1 1" : "0.95 0.97 0.99");
            }
            if (_group is not null && _sums.Count > 0) Total(subtotal, _options.SubtotalLabel);
            _group = null;
        }
        if (_sums.Count > 0) Total(grand, _options.TotalLabel);
        EndPage();
        size = _size;
    }

    private string Format(int column, object? value) => value is IFormattable formattable
        ? formattable.ToString(_options.Formats.GetValueOrDefault(column), _options.Culture)
        : value?.ToString() ?? "";

    private void Total(decimal[] sums, string label)
    {
        var values = new string[sums.Length];
        Array.Fill(values, "");
        if (_label >= 0) values[_label] = label;
        foreach (int i in _sums) values[i] = Format(i, sums[i]);
        Row(values, "0.84 0.91 0.96", true);
    }

    private void Heading()
    {
        if (_group is null) return;
        foreach (var line in Lines(_group, 120))
        {
            if (_y < 58) throw new InvalidOperationException("PDF group exceeds the page height.");
            Text(line, 40, _y - 13, true);
            _y -= 18;
        }
    }

    private void StartPage()
    {
        if (_page.Length > 0) EndPage();
        _y = 562;
        foreach (var line in Lines(_options.Title, 85))
        {
            Text(line, 36, _y, true, 14);
            _y -= 20;
        }
        _y -= 5;
        Row(_headers, "0.12 0.24 0.35", true, true);
        Heading();
        if (_y < 110) throw new InvalidOperationException("PDF headings exceed the page budget.");
    }

    private void EndPage()
    {
        Text((_pages.Count + 1).ToString(CultureInfo.InvariantCulture), 766, 22, true);
        _size = checked(_size + _page.Length);
        if (_size > 32 * 1024 * 1024) throw new InvalidOperationException("PDF exceeds 32 MiB.");
        _pages.Add(_page.ToString());
        _page.Clear();
    }

    private void Row(string[] cells, string color, bool bold = false, bool header = false)
    {
        var lines = cells.Select(value => Lines(value, (_width - 12) / 6)).ToArray();
        int height = lines.Max(values => values.Length) * 12 + 9;
        if (!header && _y - height < 40) StartPage();
        if (_y - height < 40) throw new InvalidOperationException("PDF row exceeds the page height.");
        _page.Append(CultureInfo.InvariantCulture, $"{color} rg 36 {_y - height} {_width * cells.Length} {height} re f\n");
        for (int i = 0; i < lines.Length; i++)
        {
            for (int line = 0; line < lines[i].Length; line++)
            {
                var text = lines[i][line];
                int x = 42 + _width * i;
                if (!header && _sums.Contains(i)) x += _width - 12 - (int)Math.Ceiling(text.Length * (_font is null ? 5.4m : _font.Width * 0.009m));
                Text(text, x, _y - 14 - line * 12, bold, 9, header);
            }
        }
        _y -= height;
    }

    private static string[] Lines(string value, int width)
    {
        if (value.Length > width * 35) throw new InvalidOperationException("PDF text exceeds the page height.");
        if (value.Length <= width) return [value];
        var lines = new List<string>();
        for (int i = 0; i < value.Length;)
        {
            int length = Math.Min(width, value.Length - i);
            if (char.IsHighSurrogate(value[i + length - 1]) && i + length < value.Length) length--;
            lines.Add(value.Substring(i, length));
            i += length;
        }
        return lines.ToArray();
    }

    private void Text(string value, int x, int y, bool bold, int size = 9, bool white = false)
    {
        var literal = _font?.Encode(value) ?? GridPdfWriter.Encode(value);
        var ink = white ? "1 1 1" : "0.1 0.18 0.26";
        _page.Append(CultureInfo.InvariantCulture, $"BT {ink} rg /F{(bold ? 2 : 1)} {size} Tf {x} {y} Td <{literal}> Tj ET\n");
    }
}
