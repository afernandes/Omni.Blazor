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
    /// <summary>Raised after a successful edit.</summary>
    [Parameter] public EventCallback<Worksheet> Changed { get; set; }

    private string RootCss => CssBuilder.Default("omni-spreadsheet").AddClass(Class).Build();
    private int _index;
    private Worksheet Sheet => Book.Sheets[_index];
    private Worksheet? _bound;
    private IEnumerable<int> _rows = [];
    private DataGridCellRange _range = new(0, 1, 0, 1);
    private CellAddress Address => new(_range.Top, _range.Left - 1);
    private string _formula = "";
    private string _message = "";

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (_index >= Book.Sheets.Count) _index = 0;
        if (Book.Sheets.Count > 0 && _bound != Sheet) BindSheet();
    }

    private static readonly string[] Formats = ["G", "C2", "N2", "P2"];

    private string FormatLabel(string format) => format switch
    {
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
        _bound = Sheet;
        _rows = Enumerable.Range(0, Sheet.Rows);
        Select(new(0, 1, 0, 1));
    }

    private void Select(DataGridCellRange? selection)
    {
        if (selection is not { Left: > 0 } range) return;
        _range = range;
        _formula = Sheet.Raw(Address);
        _message = Sheet.Display(Address);
    }

    private int Span(int row, int col) => col == 0 ? 1 : Sheet.Span(new(row, col - 1));
    private string Raw(int row, int col) => col == 0 ? "" : Sheet.Raw(new(row, col - 1));
    private string? CellCss(int row, int col) => col == 0 ? null :
        Sheet.ConditionalClass?.Invoke(new(row, col - 1), Sheet.Value(new(row, col - 1)));

    private string? Validate(IReadOnlyList<DataGridCellChange<int>> cells) =>
        cells.Select(c => Sheet.Validate(new(c.Row, c.Column - 1), c.Text)).FirstOrDefault(error => error != null);

    private Task ApplyAsync(IReadOnlyList<DataGridCellChange<int>> cells) =>
        UpdateAsync(() => Sheet.Apply(cells.Select(c => (new CellAddress(c.Row, c.Column - 1), c.Text))));

    private Task AcceptAsync() => UpdateAsync(() => Sheet.Apply([(Address, _formula)]));
    private Task KeyAsync(KeyboardEventArgs e) => e.Key == "Enter" ? AcceptAsync() : Task.CompletedTask;
    private Task Fill() => UpdateAsync(() => Sheet.Fill(Address, new(_range.Bottom, _range.Right - 1)));
    private Task Undo() => UpdateAsync(Sheet.Undo);
    private Task Redo() => UpdateAsync(Sheet.Redo);
    private Task SetFormat(string format) => UpdateAsync(() => Sheet.Format(Address, format));
    private Task Merge() => UpdateAsync(() =>
    {
        if (_range.Top != _range.Bottom) throw new InvalidOperationException("#REF!");
        Sheet.Merge(Address, Sheet.Span(Address) > 1 ? 1 : _range.Right - _range.Left + 1);
    });

    private async Task UpdateAsync(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            _message = ex.Message;
            return;
        }
        Select(_range);
        await Changed.InvokeAsync(Sheet);
    }
}
