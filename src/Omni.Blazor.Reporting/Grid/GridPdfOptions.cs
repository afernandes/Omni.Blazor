using System.Globalization;

namespace Omni.Blazor.Reporting;

/// <summary>A4 report in landscape orientation. Column positions follow the configured export order.
/// Wide tables are split into panels, repeating the group or first column.</summary>
public sealed record GridPdfOptions(string Title)
{
    /// <summary>Optional trusted, embeddable monospace TrueType font for Unicode text without complex shaping.
    /// Without a font, uses Courier and Windows-1252. The supplied bytes are embedded in full.</summary>
    public ReadOnlyMemory<byte> TrueTypeFont { get; init; }
    public int? GroupColumn { get; init; }
    public IReadOnlyList<int> SumColumns { get; init; } = [];
    public IReadOnlyDictionary<int, string> Formats { get; init; } = new Dictionary<int, string>();
    public CultureInfo Culture { get; init; } = CultureInfo.CurrentCulture;
    public string TotalLabel { get; init; } = "Total";
    public string SubtotalLabel { get; init; } = "Subtotal";
}
