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
    /// <summary>Maximum characters in each version. Default 100,000.</summary>
    [Parameter] public int MaxCharacters { get; set; } = 100_000;
    /// <summary>Maximum line comparison matrix cells. Also bounds the cumulative additional refinement work. Default 1,000,000.</summary>
    [Parameter] public int MaxComparisonCells { get; set; } = 1_000_000;
    /// <summary>Accessible title for the comparison region and table.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    private IReadOnlyList<TextDiffRow> _rows = [];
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
        RegisterParameter<(string?, string?, int, int, DiffGranularity, bool)>(nameof(Before))
            .WithParameter(() => (Before, After, MaxCharacters, MaxComparisonCells, Granularity,
                SideBySide && Granularity == DiffGranularity.Line))
            .WithChangeHandler(Recompute).Attach();
    }

    private void Recompute()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxCharacters);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxComparisonCells);
        try
        {
            var lines = TextDiff.Compare(Before ?? "", After ?? "", MaxCharacters, MaxComparisonCells);
            _rows = Granularity == DiffGranularity.Line && !SideBySide
                ? lines.Select(TextDiffRow.FromLine).ToArray()
                : new TextDiffRefinement(Granularity, MaxComparisonCells).Build(lines);
            _limitExceeded = false;
        }
        catch (ArgumentOutOfRangeException)
        {
            _rows = [];
            _limitExceeded = true;
        }
        StateHasChanged();
    }
}
