using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    private bool _savingRow;

    private int? _editingRowIndex;
    private bool _editingGroupedRow;
    private OmniDataGridColumn<TItem>? _editingColumn;

    private bool ShowsEditor(OmniDataGridColumn<TItem> column) =>
        column.EditTemplate is not null && (EditMode == DataGridEditMode.Row || ReferenceEquals(column, _editingColumn));

    private bool IsEditingRow(TItem row, int index = -1) =>
        _editingRowIndex == index && (typeof(TItem).IsValueType
            ? EqualityComparer<TItem>.Default.Equals(_editingRow, row)
            : ReferenceEquals(_editingRow, row));

    private void BeginEdit(TItem row, int index = -1, OmniDataGridColumn<TItem>? column = null)
    {
        if (_savingRow || _editingRowIndex.HasValue || _editor.HasValue || _pasting || IsDataLoading) return;
        if (EditMode == DataGridEditMode.None || (EditMode == DataGridEditMode.Cell) != (column is not null)) return;
        _focusedEditor = null;
        _editingColumn = column;
        _editingRow = row;
        _editingRowIndex = index;
        _editingGroupedRow = IsGroupMode;
    }

    private void CancelEdit()
    {
        if (_savingRow) return;
        _editingRow = default;
        _editingColumn = null;
        _editingRowIndex = null;
    }

    private void ReconcileRowEdit()
    {
        if (_editingRowIndex is not { } index || _savingRow) return;
        if (EditMode == DataGridEditMode.None || _editingGroupedRow != IsGroupMode ||
            (EditMode == DataGridEditMode.Cell) != (_editingColumn is not null) ||
            _editingColumn is not null && (_editingColumn.EditTemplate is null || !VisibleColumns.Contains(_editingColumn)))
        {
            CancelEdit();
            return;
        }
        if (RemoteVirtualize) return;
        if (IsGroupMode)
        {
            if ((uint)index >= _flatGroupRows.Count || _flatGroupRows[index].Kind != GroupRowKind.Data ||
                !IsEditingRow(_flatGroupRows[index].Item!, index))
                CancelEdit();
        }
        else if (index >= 0 && (index >= _view.Count || !IsEditingRow(_view[index], index)))
        {
            CancelEdit();
        }
    }

    private async Task SaveAsync(TItem row, int index = -1)
    {
        if (_savingRow || !IsEditingRow(row, index) || _disposeState != 0) return;
        _savingRow = true;
        try
        {
            await RowUpdated.InvokeAsync(row);
            _editingRow = default;
            _editingColumn = null;
            _editingRowIndex = null;
        }
        catch (OperationCanceledException)
        {
            // Finish the UI event normally so Blazor renders the restored actions.
        }
        finally
        {
            _savingRow = false;
            ReconcileRowEdit();
        }
    }

    /// <summary>Use F2 or double-click to edit text cells. Requires range selection and both paste callbacks.</summary>
    [Parameter] public bool AllowCellEditing { get; set; }

    /// <summary>Stage validated edits until CommitBatchAsync. Changes of page or column order discard the page draft.</summary>
    [Parameter] public bool AllowBatchEditing { get; set; }

    /// <summary>Drag the selected corner to repeat the source area. Requires both paste callbacks.</summary>
    [Parameter] public bool AllowFillHandle { get; set; }

    /// <summary>Keep previous selections when Ctrl or Command is held. Copy and paste use the primary rectangle.</summary>
    [Parameter] public bool AllowMultipleRanges { get; set; }

    /// <summary>Returns additional CSS classes for a row and logical column.</summary>
    [Parameter] public Func<TItem, int, string?>? CellClass { get; set; }

    /// <summary>Number of leading fixed-height rows pinned below the header for flat, nonvirtual pages.</summary>
    [Parameter] public int FrozenRows { get; set; }

    /// <summary>Additional heading above consecutive columns with the same label.</summary>
    [Parameter] public Func<string, string?>? ColumnGroup { get; set; }

    /// <summary>Horizontal span for a flat data cell. Zero skips covered cells. Disable column virtualization while merging.</summary>
    [Parameter] public Func<TItem, int, int>? CellSpan { get; set; }

    /// <summary>Raw value for the text editor before formatting.</summary>
    [Parameter] public Func<TItem, int, string>? EditText { get; set; }

    private readonly CellEditBuffer _draft = new();
    private readonly List<DataGridCellRange> _secondary = [];
    private (int Row, int Column)? _editor;
    private string _inputText = "";
    private (int Row, int Column)? _invalidCell;
    private bool CanEditCells => AllowCellEditing && CanPaste;
    /// <summary>Validate each staged cell. Return a message to block commit while retaining the editable draft.</summary>
    [Parameter] public Func<DataGridCellChange<TItem>, string?>? ValidateCell { get; set; }

    /// <summary>Validate each staged cell asynchronously before batch validation. Return a message to retain the draft and block the save.</summary>
    [Parameter] public Func<DataGridCellChange<TItem>, CancellationToken, ValueTask<string?>>? ValidateCellAsync { get; set; }

    /// <summary>Validate the complete draft before saving. Return errors by zero-based cell address. Cancelled when the draft expires.</summary>
    [Parameter]
    public Func<IReadOnlyList<DataGridCellChange<TItem>>, CancellationToken,
        ValueTask<IReadOnlyDictionary<(int Row, int Column), string>>>? ValidateBatchAsync
    { get; set; }

    private CancellationTokenSource? _batchValidation;
    private readonly Dictionary<(int Row, int Column), string> _cellErrors = new();

    /// <summary>Read-only snapshot of staged values with row, column and property identity.</summary>
    public IReadOnlyList<DataGridCellChange<TItem>> PendingCells => _draft.Addresses.Select(p =>
        new DataGridCellChange<TItem>(_view[p.Row], p.Row, p.Column,
            _logicalColumns[p.Column].ResolvedPropertyName, _draft[p.Row, p.Column]!)).ToList().AsReadOnly();

    /// <summary>Current validation message at a zero-based draft coordinate.</summary>
    public string? GetCellError(int row, int column) => _cellErrors.GetValueOrDefault((row, column));

    private void ValidateDraft(IReadOnlyList<DataGridCellChange<TItem>>? cells = null)
    {
        _cellErrors.Clear();
        if (ValidateCell is null) return;
        foreach (var cell in cells ?? PendingCells)
            if (ValidateCell(cell) is { Length: > 0 } message)
                _cellErrors[(cell.Row, cell.Column)] = message;
    }

    public int PendingChanges => _draft.Count;
    public bool CanUndoBatch => _draft.CanUndo;
    public bool CanRedoBatch => _draft.CanRedo;
    public IReadOnlyList<DataGridCellRange> SelectedRanges =>
        _range is { } range ? [.. _secondary, range] : [];

    private bool Selected(int row, int column) =>
        _range?.Contains(row, column) == true || _secondary.Any(r => r.Contains(row, column));

    private string ReadCell(int row, int column) =>
        _draft[row, column] ?? _logicalColumns[column].GetCellText(_view[row]) ?? string.Empty;

    private void ClearDraft()
    {
        CancelSafely(_batchValidation);
        _issueFocus = null;
        _draft.Clear();
        _versions.Clear();
        _conflicts.Clear();
        if (!UnconfirmedOperation.HasValue) _batchMessage = null;
        _cellErrors.Clear();
        _invalidCell = _editor = null;
    }

    private IEnumerable<(string? Title, int Span)> HeadingGroups()
    {
        string? title = null;
        int span = 0;
        foreach (var slot in _slots)
        {
            var next = slot.Column is null ? null : ColumnGroup!(slot.Column.ResolvedPropertyName);
            if (span > 0 && title != next)
            {
                yield return (title, span);
                span = 0;
            }
            span++;
            title = next;
        }
        if (span > 0) yield return (title, span);
    }

    [JSInvokable]
    public async Task GridBeginEdit(int version, int row, int column)
    {
        if (!CanEditCells || _editor.HasValue || _pasting || _disposeState != 0 || version != _rangeVersion ||
            (uint)row >= _view.Count || (uint)column >= _logicalColumns.Length ||
            _logicalColumns[column].Template is not null) return;
        _inputText = _draft[row, column] ?? EditText?.Invoke(_view[row], column) ?? ReadCell(row, column);
        _invalidCell = null;
        _editor = (row, column);
        await SelectRangeAsync(new(row, column, row, column));
    }

    /// <summary>Enable spreadsheet navigation within mounted cells. Tab advances horizontally, Enter vertically. Shift reverses direction.</summary>
    [Parameter] public bool SpreadsheetNavigation { get; set; }

    /// <summary>Extend two numbers, dates, month names or matching numbered identifiers in a single row or column.</summary>
    [Parameter] public bool FillSeries { get; set; }

    private async Task EditKeyAsync(KeyboardEventArgs args)
    {
        if (_pasting || args.IsComposing) return;
        if (args.Key == "Escape") _editor = _invalidCell = null;
        if (_editor is not { } current || args.AltKey || args.CtrlKey || args.MetaKey ||
            (args.Key != "Enter" && (args.Key != "Tab" || !SpreadsheetNavigation))) return;
        var version = _rangeVersion;
        await FinishEditAsync();
        if (_editor.HasValue || !SpreadsheetNavigation || version != _rangeVersion || _disposeState != 0) return;
        int delta = args.ShiftKey ? -1 : 1;
        int row = current.Row + (args.Key == "Enter" ? delta : 0);
        int column = current.Column + (args.Key == "Tab" ? delta : 0);
        if ((uint)row < _view.Count && (uint)column < _logicalColumns.Length)
            await SelectRangeAsync(new(row, column, row, column));
    }

    private async Task FinishEditAsync()
    {
        if (_editor is not { } address || _pasting || _disposeState != 0) return;
        var original = _draft[address.Row, address.Column] ??
            EditText?.Invoke(_view[address.Row], address.Column) ?? ReadCell(address.Row, address.Column);
        if (original == _inputText)
        {
            _editor = _invalidCell = null;
            return;
        }
        if (_inputText.IndexOfAny(['\r', '\n', '\t']) >= 0)
        {
            _invalidCell = address;
            await PasteRejected.InvokeAsync("shape");
            return;
        }

        var version = _rangeVersion;
        if (AllowBatchEditing && ValidateCell?.Invoke(new(_view[address.Row], address.Row, address.Column,
            _logicalColumns[address.Column].ResolvedPropertyName, _inputText)) is { Length: > 0 } message)
        {
            _invalidCell = address;
            await PasteRejected.InvokeAsync(message);
            return;
        }
        var applied = await PasteAtAsync(_inputText, new(address.Row, address.Column, address.Row, address.Column));
        if (version == _rangeVersion && applied) _editor = null;
    }

    [JSInvokable]
    public async Task GridFill(int version, int row, int column)
    {
        if (_disposeState != 0 || !AllowFillHandle || !CanPaste || version != _rangeVersion || _range is not { } source ||
            row < source.Bottom || column < source.Right || row >= _view.Count || column >= _logicalColumns.Length)
            return;
        var area = new DataGridCellRange(source.Top, source.Left, row, column);
        if ((long)(row - area.Top + 1) * (column - area.Left + 1) > MaxCells)
        {
            await PasteRejected.InvokeAsync("size");
            return;
        }
        bool horizontal = source.Bottom == source.Top && row == source.Top && source.Right == source.Left + 1;
        bool vertical = source.Left == source.Right && column == source.Left && source.Bottom == source.Top + 1;
        var sequence = FillSeries && (horizontal || vertical)
            ? GridFillSeries.Create(ReadCell(source.Top, source.Left), ReadCell(source.Bottom, source.Right), FormattingCulture)
            : null;
        var text = new System.Text.StringBuilder();
        for (int r = area.Top; r <= row; r++)
        {
            if (r > area.Top) text.Append('\n');
            for (int c = area.Left; c <= column; c++)
            {
                if (c > area.Left) text.Append('\t');
                var value = ReadCell(area.Top + (r - area.Top) % (source.Bottom - area.Top + 1),
                    area.Left + (c - area.Left) % (source.Right - area.Left + 1));
                if (sequence is not null && (r > source.Bottom || c > source.Right))
                {
                    try
                    {
                        var step = horizontal ? c - source.Left : r - source.Top;
                        value = sequence(step);
                    }
                    catch (Exception error) when (error is OverflowException or ArgumentOutOfRangeException)
                    {
                        await PasteRejected.InvokeAsync("overflow");
                        return;
                    }
                }
                if (value.Length > MaxCharacters - text.Length)
                {
                    await PasteRejected.InvokeAsync("size");
                    return;
                }
                text.Append(value.ReplaceLineEndings(" ").Replace('\t', ' '));
            }
        }
        text.Append('\n');
        await PasteAtAsync(text.ToString(), area);
    }

    [JSInvokable]
    public void GridHistory(int version, bool redo)
    {
        if (!AllowBatchEditing || _editor.HasValue || version != _rangeVersion) return;
        if (redo && CanRedoBatch) RedoBatch();
        else if (!redo && CanUndoBatch) UndoBatch();
    }

    public void UndoBatch() => UpdateDraft(_draft.Undo);
    public void RedoBatch() => UpdateDraft(_draft.Redo);
    public void CancelBatch() => UpdateDraft(ClearDraft);

    private void UpdateDraft(Action update)
    {
        if (_pasting || _disposeState != 0) return;
        if (UnconfirmedOperation.HasValue || (_conflicts.Count > 0 && update != ClearDraft)) return;
        update();
        _batchMessage = null;
        ValidateDraft();
        _invalidCell = null;
        StateHasChanged();
    }

    public async Task CommitBatchAsync()
    {
        if (!CanPaste || _editor.HasValue || _pasting || _draft.Count == 0 || _disposeState != 0) return;
        _pasting = true;
        var version = _rangeVersion;
        try
        {
            _batchMessage = null;
            var batch = PendingCells;
            ValidateDraft(batch);
            if (_cellErrors.Count > 0)
            {
                await PasteRejected.InvokeAsync(_cellErrors.Values.First());
                return;
            }
            if (ValidatePaste!(batch) is { } error)
            {
                await PasteRejected.InvokeAsync(error);
                return;
            }
            if (ValidateCellAsync is not null || ValidateBatchAsync is not null)
            {
                using var source = new CancellationTokenSource();
                _batchValidation = source;
                try
                {
                    if (ValidateCellAsync is { } validateCell)
                    {
                        foreach (var cell in batch)
                        {
                            var errorMessage = await validateCell(cell, source.Token);
                            if (source.IsCancellationRequested || version != _rangeVersion || _disposeState != 0) return;
                            if (!string.IsNullOrWhiteSpace(errorMessage)) _cellErrors[(cell.Row, cell.Column)] = errorMessage;
                        }
                        if (_cellErrors.Count > 0)
                        {
                            await PasteRejected.InvokeAsync(_cellErrors.Values.First());
                            return;
                        }
                    }
                    if (ValidateBatchAsync is { } validate)
                    {
                        var errors = await validate(batch, source.Token);
                        if (source.IsCancellationRequested || version != _rangeVersion || _disposeState != 0) return;
                        foreach (var (address, message) in errors)
                        {
                            if (_draft[address.Row, address.Column] is null || string.IsNullOrWhiteSpace(message))
                                throw new InvalidOperationException("Expected an error for a pending cell.");
                            _cellErrors[address] = message;
                        }
                        if (_cellErrors.Count != 0)
                        {
                            await PasteRejected.InvokeAsync(_cellErrors.Values.First());
                            return;
                        }
                    }
                }
                catch (OperationCanceledException) when (source.IsCancellationRequested) { return; }
                finally { _batchValidation = null; }
            }
            try
            {
                if (!await PersistBatchAsync(batch, version)) return;
            }
            catch (GridBatchConflictException conflict)
            {
                if (version != _rangeVersion || _disposeState != 0) return;
                if (_draft[conflict.Row, conflict.Column] is null) throw;
                _cellErrors[(conflict.Row, conflict.Column)] = conflict.Message;
                await PasteRejected.InvokeAsync(conflict.Message);
                return;
            }
            if (version == _rangeVersion) ClearDraft();
        }
        finally
        {
            _pasting = false;
            if (_disposeState == 0) StateHasChanged();
        }
    }

    /// <summary>Select a semantic tone for each data row.</summary>
    [Parameter] public Func<TItem, GridTone>? RowTone { get; set; }

    /// <summary>Decorate flat cells using their logical index. Provide indicator text to explain color cues.</summary>
    [Parameter] public Func<TItem, int, GridCellFormat?>? CellFormat { get; set; }

    private static string? ToneName(GridTone? tone) => tone switch
    {
        GridTone.Positive => "positive",
        GridTone.Attention => "attention",
        GridTone.Negative => "negative",
        _ => null
    };

    private static string BarWidth(decimal value) =>
        FormattableString.Invariant($"inline-size:{Math.Clamp(value, 0m, 100m)}%");
}
