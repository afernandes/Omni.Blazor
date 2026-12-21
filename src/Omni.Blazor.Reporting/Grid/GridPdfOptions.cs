using System.Globalization;

namespace Omni.Blazor.Reporting;

/// <summary>A4 report in landscape orientation. Column positions follow the configured export order.
/// Text must be representable in Windows-1252 for the built-in PDF fonts.</summary>
public sealed record GridPdfOptions(string Title)
{
    public int? GroupColumn { get; init; }
    public IReadOnlyList<int> SumColumns { get; init; } = [];
    public IReadOnlyDictionary<int, string> Formats { get; init; } = new Dictionary<int, string>();
    public CultureInfo Culture { get; init; } = CultureInfo.CurrentCulture;
    public string TotalLabel { get; init; } = "Total";
    public string SubtotalLabel { get; init; } = "Subtotal";
}
