using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;
using Omni.Blazor.Spreadsheet;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniSpreadsheet
{
    /// <summary>Workbook owned by the caller.</summary>
    [Parameter, EditorRequired] public Workbook Book { get; set; } = default!;
    /// <summary>Height of the scrollable viewport.</summary>
    [Parameter] public string Height { get; set; } = "480px";
    /// <summary>Leading data columns to pin.</summary>
    [Parameter] public int FrozenColumns { get; set; }
    /// <summary>Leading rows to pin. Use with small sheets as this disables row virtualization.</summary>
    [Parameter] public int FrozenRows { get; set; }
    /// <summary>Prevent changes through the component, including paste and history. The owner can still update Book.</summary>
    [Parameter] public bool ReadOnly { get; set; }
    /// <summary>Display the sheet picker and editing commands.</summary>
    [Parameter] public bool ShowToolbar { get; set; } = true;
    /// <summary>Display the address and formula editor.</summary>
    [Parameter] public bool ShowFormulaBar { get; set; } = true;
    /// <summary>Enable column dragging, content sizing and a uniform adjustable row height per sheet.</summary>
    [Parameter] public bool AllowResizing { get; set; }
    /// <summary>Offer filtering and stable sorting of a row interval by the selected column.</summary>
    [Parameter] public bool AllowRangeView { get; set; }
    /// <summary>Raised after a successful edit.</summary>
    [Parameter] public EventCallback<Worksheet> Changed { get; set; }

    private string RootCss => CssBuilder.Default("omni-spreadsheet").AddClass(Class).Build();
    private int _index;
    private Worksheet Sheet => Book.Sheets[_index];
    private Worksheet? _bound;
    private IEnumerable<int> _rows = [];
    private DataGridCellRange _range = new(0, 1, 0, 1);
    private CellAddress Address => new(_projection?[_range.Top] ?? _range.Top, _range.Left - 1);
    private string _message = "";
    private string _formula = "";

    private string FormulaText
    {
        get => ReadOnly ? Sheet.Raw(Address) : _formula;
        set { if (!ReadOnly) _formula = value; }
    }

    protected override void OnInitialized()
    {
        RegisterParameter<bool>(nameof(AllowRangeView))
            .WithParameter(() => AllowRangeView)
            .WithChangeHandler(() =>
            {
                if (!AllowRangeView && _projection is not null && Book.Sheets.Count > _index) ResetView();
            })
            .Attach();
        RegisterParameter<bool>(nameof(ReadOnly))
            .WithParameter(() => ReadOnly)
            .WithChangeHandler(() =>
            {
                _transfer = null;
                if (_bound is not null) _formula = _bound.Raw(Address);
            })
            .Attach();
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (_index >= Book.Sheets.Count) _index = 0;
        if (Book.Sheets.Count == 0)
        {
            _bound = null;
            _grid = null;
            _transfer = null;
            _rows = [];
            return;
        }
        if (_bound != Sheet) BindSheet();
    }

    private static readonly string[] Formats = ["G", "C2", "N2", "P2", "D", "N0", "P0", "F2"];

    private string FormatLabel(string format) => format switch
    {
        "D" => Texts.SheetDate,
        "N0" or "P0" or "F2" => 1234.5m.ToString(format, System.Globalization.CultureInfo.CurrentCulture),
        "C2" => Texts.SheetCurrency,
        "N2" => Texts.SheetNumber,
        "P2" => Texts.SheetPercent,
        _ => Texts.SheetGeneral
    };

    private void Switch(int index)
    {
        if ((uint)index < Book.Sheets.Count)
        {
            _index = index;
            BindSheet();
        }
    }

    private void BindSheet()
    {
        if (_bound?.Owner != Sheet.Owner) _transfer = null;
        _bound = Sheet;
        _projection = null;
        _interval = _filter = "";
        _rows = Enumerable.Range(0, Sheet.Rows);
        Select(new(0, 1, 0, 1));
    }

    private void Select(DataGridCellRange? selection)
    {
        if (selection is not { Left: > 0 } range || range.Bottom >= (_projection?.Count ?? Sheet.Rows)) return;
        _range = range;
        _formula = Sheet.Raw(Address);
        _message = Sheet.Display(Address);
    }

    private int Span(int row, int col) => col == 0 ? 1 : Sheet.Span(new(row, col - 1));
    private string Raw(int row, int col) => col == 0 ? "" : Sheet.Raw(new(row, col - 1));
    private string? CellCss(int row, int col) => col == 0 ? null :
        Sheet.GetCellClass(new(row, col - 1));

    private string? Validate(IReadOnlyList<DataGridCellChange<int>> cells) =>
        cells.Select(c => Sheet.Validate(new(c.Item, c.Column - 1), c.Text)).FirstOrDefault(error => error != null);

    private Task ApplyAsync(IReadOnlyList<DataGridCellChange<int>> cells) =>
        UpdateAsync(() => Sheet.Apply(cells.Select(c => (new CellAddress(c.Item, c.Column - 1), c.Text))));

    private Task AcceptAsync() => UpdateAsync(() => Sheet.Apply([(Address, _formula)]));
    private Task KeyAsync(KeyboardEventArgs e) => e.Key == "Enter" ? AcceptAsync() : Task.CompletedTask;
    private Task Fill() => UpdateAsync(() => Sheet.Fill(Address, SelectionEnd()));
    private int _viewVersion;
    private Task Undo() => HistoryAsync(false);
    private Task Redo() => HistoryAsync(true);

    private Task HistoryAsync(bool redo) => UpdateAsync(() =>
    {
        if (redo) Sheet.Redo();
        else Sheet.Undo();
        _viewVersion++;
    });
    private Task SetFormat(string format) => UpdateAsync(() => Sheet.Format(Address, format));
    private Task Merge() => UpdateAsync(() =>
    {
        if (_range.Top != _range.Bottom) throw new InvalidOperationException("#REF!");
        Sheet.Merge(Address, Sheet.Span(Address) > 1 ? 1 : _range.Right - _range.Left + 1);
    });

    private async Task UpdateAsync(Action action)
    {
        if (ReadOnly) return;
        try { action(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            _message = ex.Message;
            return;
        }
        Select(_range);
        await Changed.InvokeAsync(Sheet);
    }

    private OmniDataGrid<int>? _grid;
    private static readonly int[] RowSizes = [36, 44, 60, 80, 120, 180, 240];
    private string RowLabel(int size) => $"{Texts.SheetHeight} · {size}px";
    private string ColumnWidth(int column) => $"{Sheet.ColumnWidth(column)}px";
    private string RowStyle => $"--omni-sheet-row-height:{Sheet.RowHeight}px";

    private Task ResizeRowsAsync(int size) => AllowResizing
        ? UpdateAsync(() => Sheet.ResizeRows(size)) : Task.CompletedTask;

    private Task ResizeColumnAsync(DataGridColumnResizedEventArgs args)
    {
        if (!AllowResizing || args.PropertyName is null or "#") return Task.CompletedTask;
        var column = CellAddress.Parse(args.PropertyName + "1").Column;
        return UpdateAsync(() => Sheet.ResizeColumn(column, (int)Math.Round(args.Width)));
    }

    private async Task FitAsync()
    {
        if (ReadOnly || !AllowResizing || _grid is null) return;
        Sheet.FitContents(Address.Column);
        await _grid.OnColumnResized(Address.Column + 1, Sheet.ColumnWidth(Address.Column));
    }

    private SheetTransfer? _transfer;

    private void Capture(bool cut)
    {
        if (ReadOnly && cut) return;
        _transfer = null;
        try
        {
            _transfer = Sheet.Copy(new(Address, SelectionEnd()), cut);
            _message = cut ? Texts.SheetCut : Texts.SheetCopy;
        }
        catch (InvalidOperationException error)
        {
            _message = error.Message;
        }
    }

    private Task PasteAsync() => _transfer is not { } transfer ? Task.CompletedTask : UpdateAsync(() =>
    {
        if (_projection is not null && transfer.RowCount > 1) throw new InvalidOperationException("#REF!");
        transfer.PasteInto(Sheet, Address);
        if (transfer.IsCut) _transfer = null;
    });

    private IReadOnlyList<int>? _projection;
    private string _interval = "";
    private string _filter = "";

    private CellAddress SelectionEnd()
    {
        if (_projection is not null && _range.Bottom != _range.Top)
            throw new InvalidOperationException("#REF!");
        return new(_projection?[_range.Bottom] ?? _range.Bottom, _range.Right - 1);
    }

    private void ResetView()
    {
        _viewVersion++;
        BindSheet();
    }

    private void Project(bool descending)
    {
        try
        {
            var parts = _interval.Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length != 2) throw new FormatException();
            SheetRegion region = new(CellAddress.Parse(parts[0]), CellAddress.Parse(parts[1]));
            int column = Math.Clamp(Address.Column, region.Start.Column, region.End.Column);
            var indexes = Sheet.ViewRows(region, column, _filter, descending);
            if (indexes.Count == 0)
            {
                _message = Texts.SheetEmpty;
                return;
            }
            _projection = indexes;
            _rows = indexes;
            _viewVersion++;
            Select(new(0, column + 1, 0, column + 1));
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            _message = "#REF!";
        }
    }
}
