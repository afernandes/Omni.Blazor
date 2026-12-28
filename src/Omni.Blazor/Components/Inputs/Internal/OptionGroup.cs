namespace Omni.Blazor.Components;

internal readonly record struct OptionGroup(string Label, int Start, int End)
{
    // Keep provider offsets intact. A group may span two consecutive pages.
    internal static IEnumerable<OptionGroup> Runs<T>(IReadOnlyList<T> rows, Func<T, string?> groupOf)
    {
        if (rows.Count == 0) yield break;
        var first = 0;
        var label = groupOf(rows[0]) ?? string.Empty;
        for (var index = 1; index < rows.Count; index++)
        {
            var next = groupOf(rows[index]) ?? string.Empty;
            if (StringComparer.Ordinal.Equals(label, next)) continue;
            yield return new(label, first, index);
            label = next;
            first = index;
        }
        yield return new(label, first, rows.Count);
    }
}
