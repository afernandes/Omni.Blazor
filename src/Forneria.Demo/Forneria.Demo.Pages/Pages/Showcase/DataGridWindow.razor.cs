using System.Globalization;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class DataGridWindow
{
    private readonly StockPlanRow[] _rows = Enumerable.Range(1, 120).Select(n => new StockPlanRow(n)).ToArray();
    private readonly List<Action<bool>> _undo = [];
    private readonly Stack<Action<bool>> _redo = [];
    [Microsoft.AspNetCore.Components.Inject]
    private Omni.Blazor.Services.FileDownloadService Downloads { get; set; } = default!;

    private Omni.Blazor.Components.OmniDataGrid<StockPlanRow>? _grid;
    private bool _batch;
    private Task CommitAsync() => _grid!.CommitBatchAsync();
    private void Cancel() => _grid!.CancelBatch();
    private void UndoDraft() => _grid!.UndoBatch();
    private void RedoDraft() => _grid!.RedoBatch();
    private static string? Region(string name) =>
        name.StartsWith("Loja ", StringComparison.Ordinal) && int.TryParse(name.AsSpan(5), out int store)
            ? $"Região {(store - 1) / 10 + 1}" : null;
    private static string? StockClass(StockPlanRow row, int column) =>
        column > 0 && column <= StockPlanRow.Stores && row[column - 1] == 0 ? "stock-empty" : null;

    private bool _showStock = true;
    private bool _showShortages;
    private static readonly IReadOnlyDictionary<string, string> Formulas = new Dictionary<string, string>
    {
        ["SUM"] = "Soma",
        ["AVERAGE"] = "Média",
        ["MIN"] = "Mínimo",
        ["MAX"] = "Máximo"
    };

    private string _formula = "SUM";
    private DataGridCellRange? _selection;
    private string Result
    {
        get
        {
            if (_selection is not { } r || r.Left < 1 || r.Right > StockPlanRow.Stores)
                return "Selecione quantidades nas colunas de lojas.";

            var values = from row in Enumerable.Range(r.Top, r.Bottom - r.Top + 1)
                         from column in Enumerable.Range(r.Left, r.Right - r.Left + 1)
                         select (decimal)_rows[row][column - 1];
            var result = _formula switch
            {
                "MIN" => values.Min(),
                "MAX" => values.Max(),
                "AVERAGE" => values.Average(),
                _ => values.Sum()
            };
            return $"={_formula}(L{r.Top + 1}C{r.Left}:L{r.Bottom + 1}C{r.Right}) = {result:0.##}";
        }
    }

    private async Task ExportAsync()
    {
        var lines = _rows.Select(row => $"{row.Name}\t{row.Total}").Prepend("Produto\tTotal");
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", lines)));
        await Downloads.DownloadAsync("omni-estoque.tsv", stream, "text/tab-separated-values");
    }

    private bool _horizontal = true;
    private bool _vertical = true;
    private string _status = "120 produtos · 98 lojas · Produto e Total são somente leitura.";
    private string Snippet => $"""
        <OmniDataGrid TItem="StockPlanRow" Data="@_rows" Height="360px" AllowPaging="false"
                      Virtualize="{_vertical.ToString().ToLowerInvariant()}" VirtualizeColumns="{_horizontal.ToString().ToLowerInvariant()}"
                      ColumnOverscan="180" AllowCellRange
                      ValidatePaste="Validate" CellsPasted="Apply" PasteRejected="Reject">
            <Columns>
                <OmniDataGridColumn TItem="StockPlanRow" Title="Produto" Width="152px"
                                    Frozen="FrozenPosition.Left" Property="@(row => row.Name)" />
                <OmniDataGridColumn TItem="StockPlanRow" Title="Loja 1" Width="108px" Property="@(row => row[0])" />
            </Columns>
        </OmniDataGrid>
        """;

    private void Select(DataGridCellRange? range)
    {
        _selection = range;
        _status = range is { } r
            ? $"Linhas {r.Top + 1} a {r.Bottom + 1} · Colunas {r.Left + 1} a {r.Right + 1}"
            : "Seleção removida.";
    }

    private static string? ValidateQuantity(DataGridCellChange<StockPlanRow> cell) =>
        int.TryParse(cell.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var quantity) && quantity <= 999999
            ? null : "Use inteiros de 0 a 999999.";

    private string? Validate(IReadOnlyList<DataGridCellChange<StockPlanRow>> cells)
    {
        foreach (var cell in cells)
        {
            if (cell.PropertyName is null || !cell.PropertyName.StartsWith("Loja ", StringComparison.Ordinal))
                return "Produto e Total são somente leitura.";
            if (!_batch && ValidateQuantity(cell) is not null)
                return $"Quantidade inválida na linha {cell.Row + 1}, coluna {cell.Column + 1}. Use inteiros de 0 a 999999.";
        }
        return null;
    }

    private void Apply(IReadOnlyList<DataGridCellChange<StockPlanRow>> cells)
    {
        var batch = cells.Select(cell =>
        {
            int store = int.Parse(cell.PropertyName!.AsSpan(5), CultureInfo.InvariantCulture) - 1;
            return (cell.Item, Store: store, Before: cell.Item[store], After: int.Parse(cell.Text, CultureInfo.InvariantCulture));
        }).ToArray();
        void Update(bool forward)
        {
            foreach (var change in batch)
                change.Item.SetQuantity(change.Store, forward ? change.After : change.Before);
        }

        Update(true);
        if (_undo.Count == 10) _undo.RemoveAt(0);
        _undo.Add(Update);
        _redo.Clear();
        _status = $"{batch.Length} células atualizadas. Totais recalculados.";
    }

    private void Undo()
    {
        if (_undo.Count == 0) return;
        var edit = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        edit(false);
        _redo.Push(edit);
        _status = "Alteração desfeita.";
    }

    private void Redo()
    {
        if (!_redo.TryPop(out var edit)) return;
        edit(true);
        _undo.Add(edit);
        _status = "Alteração refeita.";
    }

    private void Reject(string error) => _status = error switch
    {
        "size" => "Limite de 10.000 células ou 1.048.576 caracteres.",
        "bounds" => "A colagem ultrapassa a área disponível.",
        "shape" => "Todas as linhas precisam da mesma quantidade de colunas.",
        "busy" => "Já existe uma colagem em andamento.",
        _ => error
    };

    private int _threshold = 1;
    private GridTone _tone = GridTone.Negative;
    private bool _bars = true;
    private static readonly GridTone[] Tones = [GridTone.Negative, GridTone.Attention];
    private static string ToneLabel(GridTone tone) => tone == GridTone.Negative ? "Crítico" : "Atenção";
    private void ResetFormat() => (_threshold, _tone, _bars) = (1, GridTone.Negative, true);

    private GridCellFormat? StockFormat(StockPlanRow row, int column)
    {
        if (column < 1 || column > StockPlanRow.Stores) return null;
        int units = row[column - 1];
        decimal? percent = _bars ? units * 2m : null;
        if (units < _threshold) return new(_tone, percent, units == 0 ? "Falta" : "Baixo");
        return _bars ? new(BarPercent: percent) : null;
    }

    private ValueTask<GridBatchResult> CommitPlanAsync(GridBatchCommit<StockPlanRow> request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Apply(request.Cells);
        StateHasChanged();
        return ValueTask.FromResult(new GridBatchResult(GridBatchStatus.Committed));
    }
}
