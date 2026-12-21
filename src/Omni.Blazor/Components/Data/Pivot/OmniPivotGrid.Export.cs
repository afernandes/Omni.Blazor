namespace Omni.Blazor.Components;

public partial class OmniPivotGrid<TItem>
{
    /// <summary>Snapshot the visible local matrix or the current remote page, including a header row.
    /// Local group summaries appear once, alongside the first member of each expanded group.</summary>
    public IReadOnlyList<object?[]> GetExportTable(int maxCells = 100_000, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCells);
        cancellationToken.ThrowIfCancellationRequested();
        var table = new List<object?[]>();
        void CheckSize(int rows, int columns)
        {
            if ((long)rows * columns > maxCells)
                throw new InvalidOperationException("Pivot export exceeds the requested cell limit.");
        }

        if (AggregateProvider is not null)
        {
            var page = _aggregatePage ?? throw new InvalidOperationException("No aggregate page available.");
            CheckSize(page.Rows.Count + 1, page.Columns.Count + 1);
            table.Add([Texts.PivotRows, .. page.Columns.Select(column => column.Title)]);
            foreach (var row in page.Rows)
            {
                cancellationToken.ThrowIfCancellationRequested();
                table.Add([row.Label, .. row.Values.Cast<object?>()]);
            }
            return table;
        }

        EnsureModel();
        if (_empty || LimitExceeded || _localAggregationError)
            throw new InvalidOperationException("No pivot matrix available.");
        int levels = AllowConfiguration && _subtotals ? _rows.Count - 1 : 0;
        int count = _values.Count;
        int width = checked(_rows.Count + (_visibleColLeaves.Count + levels + (RowsTotalVisible ? 1 : 0)) * count);
        CheckSize(_bodyRows.Count + (ColumnsTotalVisible ? 2 : 1), width);
        var headers = _rows.Select(FieldName).Cast<object?>().ToList();
        foreach (var leaf in _visibleColLeaves)
        {
            string prefix = _cols.Count == 0 ? "" :
                string.Join(" / ", PathTo(leaf).Select(node => node.Field.KeyText(node.Key))) + " / ";
            headers.AddRange(_values.Select(measure => prefix + FieldName(measure)));
        }
        if (RowsTotalVisible)
            headers.AddRange(_values.Select(measure => $"{TotalsText ?? Texts.Total} / {FieldName(measure)}"));
        foreach (var field in _rows.Take(levels))
            headers.AddRange(_values.Select(measure => $"{Texts.PivotSubtotals} / {FieldName(field)} / {FieldName(measure)}"));
        table.Add(headers.ToArray());

        var path = new string?[_rows.Count];
        foreach (var row in _bodyRows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cells = new object?[width];
            foreach (var header in row.Headers)
            {
                path[header.Indent] = header.Text;
                if (header.ColSpan > 1) Array.Clear(path, header.Indent + 1, header.ColSpan - 1);
                if (header.Subtotals.Length > 0)
                    header.Subtotals.CopyTo(cells, width - (levels - header.Indent) * count);
            }
            path.CopyTo(cells, 0);
            row.Values.CopyTo(cells, path.Length);
            if (RowsTotalVisible) row.RowTotals.CopyTo(cells, path.Length + row.Values.Length);
            table.Add(cells);
        }
        if (ColumnsTotalVisible)
        {
            var footer = new object?[width];
            footer[0] = GrandTotalText ?? Texts.GrandTotal;
            for (int i = 0; i < _colTotals.Length; i++) _colTotals[i].CopyTo(footer, path.Length + i * count);
            if (RowsTotalVisible) _grand.CopyTo(footer, path.Length + _colTotals.Length * count);
            table.Add(footer);
        }
        return table;
    }
}
