namespace Omni.Blazor.Spreadsheet;

/// <summary>Formatted report using zero-based positions in the ordered export. A group column cannot be summed.</summary>
public sealed record GridXlsxOptions
{
    public int? GroupColumn { get; init; }
    public IReadOnlyList<int> SumColumns { get; init; } = [];
    public string TotalLabel { get; init; } = "Total";
    public string SubtotalLabel { get; init; } = "Subtotal";
}
