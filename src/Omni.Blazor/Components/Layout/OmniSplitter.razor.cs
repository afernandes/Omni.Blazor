using System.Globalization;

namespace Omni.Blazor.Components;

public partial class OmniSplitter
{
    private static string PercentText(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private string PaneLabel(OmniSplitterPane pane, int index)
    {
        if (pane.Attributes?.TryGetValue("aria-label", out var label) == true
            && label is string text && !string.IsNullOrWhiteSpace(text))
            return text;

        return string.Format(FormattingCulture, Texts.SplitterPaneLabel, index + 1);
    }

    private bool CanResize(int index) =>
        index >= 0 && index + 1 < _panes.Count
        && _panes[index] is { Resizable: true, IsCollapsed: false }
        && _panes[index + 1] is { Resizable: true, IsCollapsed: false };

    private (double Min, double Max) GetLimits(int index)
    {
        var first = _panes[index];
        var second = _panes[index + 1];
        double total = _percents[index] + _percents[index + 1];
        double min = Math.Max(ParseToPercent(first.Min, _containerSize) ?? 0,
            total - (ParseToPercent(second.Max, _containerSize) ?? 100));
        double max = Math.Min(ParseToPercent(first.Max, _containerSize) ?? 100,
            total - (ParseToPercent(second.Min, _containerSize) ?? 0));
        return (min, max);
    }
}
