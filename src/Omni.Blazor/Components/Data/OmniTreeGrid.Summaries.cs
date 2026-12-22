using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Measure for branch totals. Return null for non-participating rows, such as category headers.</summary>
    [Parameter] public Func<TItem, decimal?>? Measure { get; set; }

    /// <summary>Render a subtotal beside each expanded branch with participating values.</summary>
    [Parameter] public RenderFragment<TreeGridSummary>? SubtotalTemplate { get; set; }

    /// <summary>Render the total of the filtered, expanded hierarchy below the viewport.</summary>
    [Parameter] public RenderFragment<TreeGridSummary>? GrandTotalTemplate { get; set; }

    /// <summary>Snapshot of the current view, including rows outside the virtual window. The final entry is the grand total.</summary>
    private TreeGridSummary[] Summarize(decimal?[]? measures = null, CancellationToken token = default)
    {
        var result = new TreeGridSummary[Rows.Count + 1];
        if (Measure is null) return result;
        var stack = new Stack<int>();
        for (int i = 0; i <= Rows.Count; i++)
        {
            while (stack.TryPeek(out int previous) && (i == Rows.Count || Rows[previous].Level >= Rows[i].Level))
            {
                stack.Pop();
                int parent = stack.TryPeek(out int index) ? index : Rows.Count;
                result[parent] = result[parent].Merge(result[previous]);
            }
            if (i == Rows.Count) break;
            token.ThrowIfCancellationRequested();
            stack.Push(i);
            if (Measure(_pending.Count == 0 ? Rows[i].Item : Presented(Rows[i])) is decimal value)
            {
                if (measures is not null) measures[i] = value;
                result[i] = new(1, value, value, value);
            }
        }
        return result;
    }

    /// <summary>Aggregate all rows in the current view or one branch identified by its stable key.</summary>
    public TreeGridSummary GetSummary(object? branchKey = null)
    {
        int index = branchKey is null ? Rows.Count : RowIndex(branchKey);
        if (index < 0) throw new KeyNotFoundException("Branch is outside the current view.");
        return Summarize()[index];
    }

    private bool IsBranch(int index) => index + 1 < Rows.Count && Rows[index + 1].Level > Rows[index].Level;

    /// <summary>Export the committed view with a measure column, closing branch subtotals and a grand total.</summary>
    public IReadOnlyList<object?[]> GetSummaryExportTable(string measureTitle, string subtotalLabel, string totalLabel,
        int maxCells = 100_000, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(measureTitle);
        ArgumentException.ThrowIfNullOrWhiteSpace(subtotalLabel);
        ArgumentException.ThrowIfNullOrWhiteSpace(totalLabel);
        if (Measure is null || _pending.Count > 0 || _editKey is not null)
            throw new InvalidOperationException("Configure a measure and finish edits before reporting.");
        cancellationToken.ThrowIfCancellationRequested();
        var columns = VisibleColumns;
        int branches = 0;
        for (int i = 0; i < Rows.Count; i++)
            if (IsBranch(i)) branches++;
        if (columns.Count == 0 || ((long)Rows.Count + branches + 2) * (columns.Count + 2) > maxCells)
            throw new InvalidOperationException("Invalid or oversized summary table.");
        var measures = new decimal?[Rows.Count];
        var summaries = Summarize(measures, cancellationToken);
        var result = new List<object?[]> { new object?[] { Texts.HierarchyLevel }
            .Concat(columns.Select(column => column.Title)).Append(measureTitle).ToArray() };
        var open = new Stack<int>();
        for (int i = 0; i <= Rows.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            while (open.TryPeek(out int parent) && (i == Rows.Count || Rows[i].Level <= Rows[parent].Level))
            {
                open.Pop();
                var subtotal = new object?[columns.Count + 2];
                subtotal[0] = $"{subtotalLabel} {Rows[parent].Level + 1}";
                subtotal[1] = columns[0].GetText(Rows[parent].Item);
                subtotal[^1] = summaries[parent].Sum;
                result.Add(subtotal);
            }
            if (i == Rows.Count) break;
            var row = Rows[i];
            result.Add([.. ExportRow(columns, row.Item, row.Level), measures[i]]);
            if (IsBranch(i)) open.Push(i);
        }
        var total = new object?[columns.Count + 2];
        total[0] = totalLabel;
        total[^1] = summaries[^1].Sum;
        result.Add(total);
        return result;
    }
}
