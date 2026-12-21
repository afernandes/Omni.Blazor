namespace Omni.Blazor.Spreadsheet;

/// <summary>Workbook-local snapshot. A cut clears the source only as part of a successful paste.</summary>
public sealed class SheetTransfer
{
    private readonly Worksheet _sheet;
    private readonly CellAddress _start;
    private readonly List<(CellAddress Source, string Text)> _cells = [];
    private bool _consumed;

    internal int RowCount => _cells[^1].Source.Row - _start.Row + 1;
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

    public void Paste(CellAddress destination) => PasteInto(_sheet, destination);

    public void PasteInto(Worksheet sheet, CellAddress destination)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        bool across = sheet != _sheet;
        if (across && (_sheet.Owner is null || _sheet.Owner != sheet.Owner))
            throw new InvalidOperationException("#REF!");
        if (_consumed || !sheet.CanEdit(destination)) throw new InvalidOperationException("#REF!");
        var edits = new Dictionary<CellAddress, string>();
        if (IsCut)
        {
            foreach (var (source, text) in _cells)
            {
                if (_sheet.Raw(source) != text || !_sheet.CanEdit(source) || _sheet.Span(source) != 1)
                    throw new InvalidOperationException("#REF!");
                if (!across) edits[source] = "";
            }
        }

        int rows = destination.Row - _start.Row;
        int columns = destination.Column - _start.Column;
        foreach (var (source, text) in _cells)
        {
            CellAddress target = new(source.Row + rows, source.Column + columns);
            if (sheet.Span(target) != 1) throw new InvalidOperationException("#REF!");
            edits[target] = IsCut ? text : CellAddress.Translate(text, rows, columns);
        }
        var values = edits.Select(pair => (pair.Key, pair.Value));
        if (across && IsCut) _sheet.MoveTo(sheet, _cells.Select(c => (c.Source, "")), values);
        else sheet.Apply(values);
        _consumed = IsCut;
    }
}
