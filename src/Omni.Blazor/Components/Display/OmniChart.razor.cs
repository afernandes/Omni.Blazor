using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniChart
{
    private string AccessibleChartName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(AriaLabel)) return AriaLabel;
            if (!string.IsNullOrWhiteSpace(Title)) return Title;
            var names = _series.Select(s => s.Title).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct();
            var label = string.Join(", ", names);
            return label.Length == 0 ? Texts.Chart : label;
        }
    }

    // The default 10px monospaced ticks use about 6px per glyph. Leave a small
    // allowance for different system fonts without shrinking the plotting area unboundedly.
    private const double TickGlyphWidth = 7;

    private (double Y, string Label)[] PrepareAxisLabels()
    {
        var ticks = YTicks().ToArray();
        var minimum = _series.Any(s => s.Type is ChartSeriesType.Bar or ChartSeriesType.StackedBar) ? 80 : 50;
        var width = ticks.Length == 0 ? 0 : ticks.Max(t => t.Label.Length) * TickGlyphWidth + 8;
        _marginL = Math.Min(VW / 3, Math.Max(minimum, width));
        return ticks;
    }

    private double TickCenter(double x, string label)
    {
        var half = Math.Min(VW / 2, label.Length * TickGlyphWidth / 2 + 1);
        return Math.Clamp(x, half, VW - half);
    }

    private int CategoryStride()
    {
        if (_categories.Length < 2) return 1;
        var spacing = Math.Max(1, (VW - _marginL - _marginR) / (_categories.Length - 1));
        var labelWidth = _categories.Max(label => label.Length) * TickGlyphWidth + 8;
        return Math.Max(1, (int)Math.Ceiling(labelWidth / spacing));
    }
}
