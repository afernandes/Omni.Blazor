using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

internal static class TextDiff
{
    public static IReadOnlyList<TextDiffLine> Compare(string before, string after, int maxCharacters, int maxCells)
    {
        if (before.Length > maxCharacters || after.Length > maxCharacters) throw new ArgumentOutOfRangeException(nameof(maxCharacters));
        string[] left = before.Length == 0 ? [] : before.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        string[] right = after.Length == 0 ? [] : after.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        if ((long)(left.Length + 1) * (right.Length + 1) > maxCells) throw new ArgumentOutOfRangeException(nameof(maxCells));
        var lengths = new int[left.Length + 1, right.Length + 1];
        for (int a = left.Length - 1; a >= 0; a--)
            for (int b = right.Length - 1; b >= 0; b--)
                lengths[a, b] = left[a] == right[b] ? lengths[a + 1, b + 1] + 1 : Math.Max(lengths[a + 1, b], lengths[a, b + 1]);
        var result = new List<TextDiffLine>();
        int i = 0, j = 0;
        while (i < left.Length || j < right.Length)
        {
            if (i < left.Length && j < right.Length && left[i] == right[j])
            { result.Add(new(TextDiffKind.Unchanged, left[i], i + 1, j + 1)); i++; j++; }
            else if (i < left.Length && (j == right.Length || lengths[i + 1, j] >= lengths[i, j + 1]))
            { result.Add(new(TextDiffKind.Removed, left[i], i + 1, null)); i++; }
            else
            { result.Add(new(TextDiffKind.Added, right[j], null, j + 1)); j++; }
        }
        return result;
    }
}
