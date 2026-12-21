namespace Omni.Blazor.Spreadsheet;

/// <summary>Formatted report using zero-based positions in the ordered export. A group column cannot be summed.</summary>
public sealed record GridXlsxOptions
{
    public int? GroupColumn { get; init; }
    public IReadOnlyList<int> SumColumns { get; init; } = [];
    public string TotalLabel { get; init; } = "Total";
    public string SubtotalLabel { get; init; } = "Subtotal";

    /// <summary>Outer to inner grouping indices, up to seven. Mutually exclusive with GroupColumn.</summary>
    public IReadOnlyList<int> GroupColumns { get; init; } = [];

    /// <summary>Excel number format codes by exported column. Applied to numbers and totals.</summary>
    public IReadOnlyDictionary<int, string> NumberFormats { get; init; } = new Dictionary<int, string>();

    /// <summary>Opaque six-digit RGB header background.</summary>
    public string HeaderBackground { get; init; } = "234568";

    /// <summary>Opaque six-digit RGB header text.</summary>
    public string HeaderForeground { get; init; } = "FFFFFF";

    /// <summary>Use bold text for summary rows.</summary>
    public bool BoldTotals { get; init; } = true;
}
