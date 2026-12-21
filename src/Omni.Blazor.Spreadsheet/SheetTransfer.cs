namespace Omni.Blazor.Spreadsheet;

/// <summary>Single-sheet snapshot. A cut clears the source only as part of a successful paste.</summary>
public sealed class SheetTransfer
{
    private readonly Worksheet _sheet;
    private readonly CellAddress _start;
    private readonly List<(CellAddress Source, string Text)> _cells = [];
    private bool _consumed;

    public bool IsCut { get; }

    internal SheetTransfer(Worksheet sheet, SheetRegion region, bool cut)
    {
        _sheet = sheet;
        _start = region.Start;
        IsCut = cut;
        if ((region.End.Row - _start.Row + 1L) * (region.End.Column - _start.Column + 1) > 10000)
            throw new InvalidOperationException("#SIZE!");
        for (int row = _start.Row; row <= region.End.Row; row++)
        {
            for (int column = _start.Column; column <= region.End.Column; column++)
            {
                CellAddress source = new(row, column);
                if (sheet.Span(source) != 1 || cut && !sheet.CanEdit(source))
                    throw new InvalidOperationException("#REF!");
                _cells.Add((source, sheet.Raw(source)));
            }
        }
    }

    public void Paste(CellAddress destination)
    {
        if (_consumed || !_sheet.CanEdit(destination)) throw new InvalidOperationException("#REF!");
        var edits = new Dictionary<CellAddress, string>();
        if (IsCut)
        {
            foreach (var (source, text) in _cells)
            {
                if (_sheet.Raw(source) != text || !_sheet.CanEdit(source) || _sheet.Span(source) != 1)
                    throw new InvalidOperationException("#REF!");
                edits[source] = "";
            }
        }

        int rows = destination.Row - _start.Row;
        int columns = destination.Column - _start.Column;
        foreach (var (source, text) in _cells)
        {
            CellAddress target = new(source.Row + rows, source.Column + columns);
            if (_sheet.Span(target) != 1) throw new InvalidOperationException("#REF!");
            edits[target] = IsCut ? text : CellAddress.Translate(text, rows, columns);
        }
        _sheet.Apply(edits.Select(pair => (pair.Key, pair.Value)));
        _consumed = IsCut;
    }
}
