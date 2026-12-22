using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    /// <summary>Enable rectangular selection and plain TSV copying for the current flat data page. Grouped, hierarchical and active row editors are excluded.</summary>
    [Parameter] public bool AllowCellRange { get; set; }

    /// <summary>Raised when a user chooses a rectangle or clears it with Escape. Coordinates are zero based.</summary>
    [Parameter] public EventCallback<DataGridCellRange?> CellRangeChanged { get; set; }

    /// <summary>Validate the complete proposed rectangle without mutating rows. Return null to accept or an explanation to reject. Required for paste.</summary>
    [Parameter] public Func<IReadOnlyList<DataGridCellChange<TItem>>, string?>? ValidatePaste { get; set; }

    /// <summary>Receives the entire validated batch once. The consumer applies it atomically. Paste is disabled without this callback and ValidatePaste.</summary>
    [Parameter] public EventCallback<IReadOnlyList<DataGridCellChange<TItem>>> CellsPasted { get; set; }

    /// <summary>Receives validation feedback or a reason code (size, bounds, shape or busy).</summary>
    [Parameter] public EventCallback<string> PasteRejected { get; set; }

    private const int MaxCells = 10_000;
    private const int MaxCharacters = 1_048_576;
    private DataGridCellRange? _range;
    private int _rangeVersion;
    private List<TItem>? _rangeView;
    private bool _pasting;

    // Use indices for duplicate values and avoid searching the full page for every virtual row.
    private ICollection<int> RangeIndices
    {
        get
        {
            var indices = Enumerable.Range(0, _view.Count);
            return indices as ICollection<int> ?? indices.ToArray();
        }
    }

    private bool RangeEnabled => AllowCellRange && !IsGroupMode && !IsHierarchyMode &&
        (EditMode == DataGridEditMode.None || !_editingRowIndex.HasValue);
    private bool CanPaste => RangeEnabled && !WriteBlocked && ValidatePaste is not null &&
        (AllowBatchEditing && CommitProvider is not null || CellsPasted.HasDelegate);

    private void SynchronizeRange(OmniDataGridColumn<TItem>[] columns)
    {
        if (!AllowBatchEditing && _draft.Count != 0) ClearDraft();
        if (!AllowCellRange && _rangeView is null) return;
        if (!RangeEnabled || !_logicalColumns.SequenceEqual(columns) ||
            (!ReferenceEquals(_view, _rangeView) && (_rangeView is null || !_view.SequenceEqual(_rangeView))))
        {
            ClearDraft();
            _secondary.Clear();
            _range = null;
            _rangeVersion++;
        }
        _rangeView = RangeEnabled ? _view : null;
    }

    /// <summary>Returns plain tab-separated text for up to 10,000 cells and 1,048,576 UTF-16 code units. Embedded line breaks and tabs become spaces.</summary>
    public string CopyRange()
    {
        if (!RangeEnabled || _range is not { } range || !ReferenceEquals(_rangeView, _view)) return string.Empty;
        var text = new StringBuilder();
        for (var r = range.Top; r <= range.Bottom; r++)
        {
            if (r > range.Top) text.Append('\n');
            for (var c = range.Left; c <= range.Right; c++)
            {
                if (c > range.Left) text.Append('\t');
                var value = ReadCell(r, c);
                if (value.Length > MaxCharacters - text.Length) return string.Empty;
                text.Append(value.ReplaceLineEndings(" ").Replace('\t', ' '));
            }
        }
        return text.ToString();
    }

    /// <summary>Select a rectangle on the current flat page, or clear the selection with null.</summary>
    public Task SelectRangeAsync(DataGridCellRange? range) => SelectRangeCoreAsync(range, false);

    private async Task SelectRangeCoreAsync(DataGridCellRange? range, bool append)
    {
        if (_disposeState != 0 || !RangeEnabled) return;
        if (range is { } rect && (rect.Top < 0 || rect.Left < 0 || rect.Bottom >= _view.Count ||
            rect.Right >= _logicalColumns.Length || (rect.Bottom - rect.Top + 1L) * (rect.Right - rect.Left + 1) > MaxCells))
            throw new ArgumentOutOfRangeException(nameof(range));
        if (AllowMultipleRanges && append && _range is { } previous && range is not null)
        {
            if (_secondary.Count == 31) _secondary.RemoveAt(0);
            _secondary.Add(previous);
        }
        else _secondary.Clear();
        _range = range;
        await InvokeAsync(StateHasChanged);
        await CellRangeChanged.InvokeAsync(range);
    }

    [JSInvokable]
    public Task GridSelectCells(int version, int anchorRow, int anchorColumn, int row, int column, bool append = false)
    {
        if (_disposeState != 0 || version != _rangeVersion || !RangeEnabled) return Task.CompletedTask;
        return SelectRangeCoreAsync(row < 0 ? null : new(anchorRow, anchorColumn, row, column), append);
    }

    [JSInvokable]
    public Task GridCutCells(int version, string copied)
    {
        if (version != _rangeVersion || !CanEditCells || _range is not { } range ||
            string.IsNullOrEmpty(copied) || copied != CopyRange()) return Task.CompletedTask;

        var line = new string('\t', range.Right - range.Left);
        return PasteAtAsync(string.Concat(Enumerable.Repeat(line + "\n", range.Bottom - range.Top + 1)), range);
    }

    [JSInvokable]
    public Task GridPasteCells(int version, string text) =>
        version == _rangeVersion ? PasteRangeAsync(text) : Task.CompletedTask;

    /// <summary>Parse TSV from the top-left selected cell. Validate all changes before invoking CellsPasted. No model properties are written by the grid.</summary>
    public Task PasteRangeAsync(string text) =>
        _range is { } range ? PasteAtAsync(text, range) : Task.CompletedTask;

    private async Task<bool> PasteAtAsync(string text, DataGridCellRange range)
    {
        if (_disposeState != 0 || !CanPaste || !ReferenceEquals(_rangeView, _view)) return false;
        if (_pasting)
        {
            await PasteRejected.InvokeAsync("busy");
            return false;
        }
        _pasting = true;
        try
        {
            if (text is null || text.Length > MaxCharacters)
            {
                await PasteRejected.InvokeAsync("size");
                return false;
            }
            var normalized = text.ReplaceLineEndings("\n");
            if (normalized.EndsWith('\n')) normalized = normalized[..^1];
            var lines = normalized.Split('\n', MaxCells + 1);
            var width = lines[0].Count(ch => ch == '\t') + 1;
            if ((long)width * lines.Length > MaxCells)
            {
                await PasteRejected.InvokeAsync("size");
                return false;
            }
            if (width > _logicalColumns.Length - range.Left || lines.Length > _view.Count - range.Top)
            {
                await PasteRejected.InvokeAsync("bounds");
                return false;
            }
            var batch = new List<DataGridCellChange<TItem>>(width * lines.Length);
            for (var r = 0; r < lines.Length; r++)
            {
                var values = lines[r].Split('\t', width + 1);
                if (values.Length != width)
                {
                    await PasteRejected.InvokeAsync("shape");
                    return false;
                }
                for (var c = 0; c < width; c++)
                {
                    var column = _logicalColumns[range.Left + c];
                    batch.Add(new(_view[range.Top + r], range.Top + r, range.Left + c, column.ResolvedPropertyName, values[c]));
                }
            }
            var changes = batch.AsReadOnly();
            var error = ValidatePaste!(changes);
            if (error is not null)
            {
                _invalidCell = (range.Top, range.Left);
                await PasteRejected.InvokeAsync(error);
                if (_disposeState == 0) StateHasChanged();
                return false;
            }
            _invalidCell = null;
            if (AllowBatchEditing)
            {
                try
                {
                    StageBatch(changes);
                }
                catch (ArgumentOutOfRangeException)
                {
                    await PasteRejected.InvokeAsync("size");
                    return false;
                }
                ValidateDraft();
            }
            else await CellsPasted.InvokeAsync(changes);
            if (_disposeState == 0) await InvokeAsync(StateHasChanged);
            return true;
        }
        finally
        {
            _pasting = false;
        }
    }

    /// <summary>Display count, sum, average and extrema for selected numbers, including valid staged values.</summary>
    [Parameter] public bool ShowSelectionSummary { get; set; }

    /// <summary>Summarize unique numeric cells. Return null when no range is selected or the sum overflows.</summary>
    public GridRangeSummary? GetSelectionSummary()
    {
        if (!RangeEnabled || _range is null) return null;
        var seen = new HashSet<(int, int)>();
        decimal sum = 0;
        decimal? min = null, max = null;
        int count = 0;
        foreach (var range in SelectedRanges)
        {
            for (var row = range.Top; row <= range.Bottom; row++)
            {
                for (var column = range.Left; column <= range.Right; column++)
                {
                    if (!seen.Add((row, column)) || GetCellError(row, column) is not null) continue;
                    decimal number;
                    if (_draft[row, column] is { } text)
                    {
                        if (!decimal.TryParse(text, System.Globalization.NumberStyles.Number, FormattingCulture, out number)) continue;
                    }
                    else
                    {
                        var value = _logicalColumns[column].Property?.Invoke(_view[row]);
                        if (value is not (byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal)) continue;
                        try { number = Convert.ToDecimal(value, FormattingCulture); }
                        catch (OverflowException) { continue; }
                    }
                    try { sum += number; }
                    catch (OverflowException) { return null; }
                    min = min.HasValue ? Math.Min(min.Value, number) : number;
                    max = max.HasValue ? Math.Max(max.Value, number) : number;
                    count++;
                }
            }
        }
        return new(count, sum, min, max);
    }
}
