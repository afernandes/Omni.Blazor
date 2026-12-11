using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

internal sealed record TextDiffRow(TextDiffLine? Before, TextDiffLine? After, IReadOnlyList<TextDiffSegment> Segments)
{
    internal TextDiffKind Kind => (Before, After) switch
    {
        (null, _) => TextDiffKind.Added,
        (_, null) => TextDiffKind.Removed,
        _ when Before.Kind == TextDiffKind.Unchanged => TextDiffKind.Unchanged,
        _ => TextDiffKind.Modified
    };

    internal static TextDiffRow FromLine(TextDiffLine line) => new(
        line.BeforeLine.HasValue ? line : null,
        line.AfterLine.HasValue ? line : null,
        []);
}
