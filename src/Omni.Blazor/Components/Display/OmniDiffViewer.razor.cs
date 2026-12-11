using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniDiffViewer
{
    /// <summary>Original plain text. Markup is always encoded.</summary>
    [Parameter] public string? Before { get; set; }
    /// <summary>Resulting plain text. Markup is always encoded.</summary>
    [Parameter] public string? After { get; set; }
    /// <summary>Show versions in separate columns, pairing related modified lines.</summary>
    [Parameter] public bool SideBySide { get; set; }
    /// <summary>Highlight complete lines (default), words or Unicode text elements.</summary>
    [Parameter] public DiffGranularity Granularity { get; set; }
    /// <summary>Compare whitespace exactly, trim line edges, or also normalize internal whitespace runs.</summary>
    [Parameter] public DiffWhitespaceMode Whitespace { get; set; }
    /// <summary>Ignore case when comparing lines and their contents.</summary>
    [Parameter] public bool IgnoreCase { get; set; }
    /// <summary>Compare continuous text across physical lines. Wrapped whitespace acts as a word separator.
    /// Line and Word use word detail, Character uses graphemes. Line numbering, pairing and folding apply only to line-based comparisons.</summary>
    [Parameter] public bool IgnoreLineBreaks { get; set; }
    /// <summary>Pair similar lines in detailed or side-by-side comparisons.</summary>
    [Parameter] public bool DetectSimilarLines { get; set; } = true;
    /// <summary>Fold unchanged regions, retaining context around each change.</summary>
    [Parameter] public bool CollapseUnchanged { get; set; }
    /// <summary>Number of unchanged lines kept visible next to each change when folding.</summary>
    [Parameter] public int ContextLines { get; set; } = 3;
    /// <summary>Maximum characters in each version. Default 100,000.</summary>
    [Parameter] public int MaxCharacters { get; set; } = 100_000;
    /// <summary>Maximum line comparison matrix cells. Also bounds the cumulative additional refinement work. Default 1,000,000.</summary>
    [Parameter] public int MaxComparisonCells { get; set; } = 1_000_000;
    /// <summary>Accessible title for the comparison region and table.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    private IReadOnlyList<TextDiffRow> _rows = [];
    private readonly Dictionary<int, int> _folds = [];
    private readonly HashSet<(int Start, int Count)> _expanded = [];
    private bool _limitExceeded;
    private string RootCss => CssBuilder.Default("omni-diff-viewer").AddClass(Class).Build();

    private static string LineCss(TextDiffKind kind) => CssBuilder.Default("omni-diff-line")
        .AddClass("omni-diff-added", kind == TextDiffKind.Added)
        .AddClass("omni-diff-removed", kind == TextDiffKind.Removed)
        .AddClass("omni-diff-modified", kind == TextDiffKind.Modified)
        .Build();

    private static string Marker(TextDiffKind kind) => kind switch
    {
        TextDiffKind.Added => "+",
        TextDiffKind.Removed => "−",
        TextDiffKind.Modified => "±",
        _ => " "
    };

    private string Describe(TextDiffKind kind) => kind switch
    {
        TextDiffKind.Added => Texts.DiffAdded,
        TextDiffKind.Removed => Texts.DiffRemoved,
        TextDiffKind.Modified => Texts.DiffModified,
        _ => Texts.DiffUnchanged
    };

    protected override void OnInitialized()
    {
        RegisterParameter<(string?, string?, int, int, DiffGranularity, bool, DiffWhitespaceMode, bool, bool, bool, int, bool)>(nameof(Before))
            .WithParameter(() => (Before, After, MaxCharacters, MaxComparisonCells, Granularity,
                SideBySide && Granularity == DiffGranularity.Line, Whitespace, IgnoreCase, DetectSimilarLines, CollapseUnchanged, ContextLines, IgnoreLineBreaks))
            .WithChangeHandler(Recompute).Attach();
    }

    private void Recompute()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxCharacters);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxComparisonCells);
        ArgumentOutOfRangeException.ThrowIfNegative(ContextLines);
        _folds.Clear();
        try
        {
            var comparison = new TextDiffComparison(Whitespace, IgnoreCase);
            if (IgnoreLineBreaks)
            {
                string before = Before ?? "";
                string after = After ?? "";
                if (before.Length > MaxCharacters || after.Length > MaxCharacters)
                    throw new ArgumentOutOfRangeException(nameof(MaxCharacters));
                var detail = Granularity == DiffGranularity.Line ? DiffGranularity.Word : Granularity;
                var segments = new TextDiffRefinement(detail, MaxComparisonCells, comparison, reflow: true).Refine(before, after);
                var kind = segments.All(s => s.Kind == TextDiffKind.Unchanged) ? TextDiffKind.Unchanged : TextDiffKind.Modified;
                _rows = [new(new(kind, before, null, null), new(kind, after, null, null), segments)];
            }
            else
            {
                var lines = TextDiff.Compare(Before ?? "", After ?? "", MaxCharacters, MaxComparisonCells, comparison);
                _rows = !DetectSimilarLines || (Granularity == DiffGranularity.Line && !SideBySide)
                    ? lines
                    : new TextDiffRefinement(Granularity, MaxComparisonCells, comparison).Build(lines);
                if (CollapseUnchanged) FindFolds();
            }
            _limitExceeded = false;
        }
        catch (ArgumentOutOfRangeException)
        {
            _rows = [];
            _limitExceeded = true;
        }
        _expanded.RemoveWhere(region => _folds.GetValueOrDefault(region.Start) != region.Count);
        StateHasChanged();
    }

    private void FindFolds()
    {
        int index = 0;
        while (index < _rows.Count)
        {
            if (_rows[index].Kind != TextDiffKind.Unchanged)
            {
                index++;
                continue;
            }

            int start = index;
            while (index < _rows.Count && _rows[index].Kind == TextDiffKind.Unchanged) index++;
            int firstHidden = start + (start == 0 ? 0 : Math.Min(index - start, ContextLines));
            int endHidden = index - (index == _rows.Count ? 0 : Math.Min(index - start, ContextLines));
            if (endHidden > firstHidden) _folds.Add(firstHidden, endHidden - firstHidden);
        }
    }

    private void ToggleRegion((int Start, int Count) region)
    {
        if (!_expanded.Remove(region)) _expanded.Add(region);
    }
}
