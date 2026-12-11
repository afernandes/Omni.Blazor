using System.Globalization;
using System.Text;
using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

/// <summary>Pairs similar lines inside a change block and refines only those pairs.</summary>
internal sealed class TextDiffRefinement(DiffGranularity granularity, int budget)
{
    private long _remaining = budget;

    internal IReadOnlyList<TextDiffRow> Build(IReadOnlyList<TextDiffLine> lines)
    {
        var rows = new List<TextDiffRow>(lines.Count);
        int index = 0;
        while (index < lines.Count)
        {
            if (lines[index].Kind == TextDiffKind.Unchanged)
            {
                rows.Add(TextDiffRow.FromLine(lines[index++]));
                continue;
            }

            var removed = new List<TextDiffLine>();
            var added = new List<TextDiffLine>();
            while (index < lines.Count && lines[index].Kind != TextDiffKind.Unchanged)
            {
                var line = lines[index++];
                (line.Kind == TextDiffKind.Removed ? removed : added).Add(line);
            }
            Align(removed, added, rows);
        }
        return rows;
    }

    private bool TrySpend(long cost)
    {
        if (cost > _remaining) return false;
        _remaining -= cost;
        return true;
    }

    private void Align(List<TextDiffLine> left, List<TextDiffLine> right, List<TextDiffRow> rows)
    {
        // Bound candidate scoring too: long lines must not be rescanned for every
        // opposite line in a large replacement block.
        long cost = left.Sum(x => (long)x.Text.Length + 1) * right.Count
            + right.Sum(x => (long)x.Text.Length + 1) * left.Count;
        if (left.Count == 0 || right.Count == 0 || !TrySpend(cost))
        {
            rows.AddRange(left.Select(TextDiffRow.FromLine));
            rows.AddRange(right.Select(TextDiffRow.FromLine));
            return;
        }

        var leftProfiles = left.Select(x => Bigrams(x.Text)).ToArray();
        var rightProfiles = right.Select(x => Bigrams(x.Text)).ToArray();
        var path = new TextDiffKind[left.Count, right.Count];
        var next = new double[right.Count + 1];
        var current = new double[right.Count + 1];
        for (int i = left.Count - 1; i >= 0; i--)
        {
            for (int j = right.Count - 1; j >= 0; j--)
            {
                double score = Math.Max(Similarity(leftProfiles[i], rightProfiles[j]),
                    CommonEdges(left[i].Text, right[j].Text));
                double paired = next[j + 1] + score;
                if (score >= 0.42 && paired >= Math.Max(next[j], current[j + 1]))
                {
                    current[j] = paired;
                    path[i, j] = TextDiffKind.Modified;
                }
                else if (next[j] >= current[j + 1])
                {
                    current[j] = next[j];
                    path[i, j] = TextDiffKind.Removed;
                }
                else
                {
                    current[j] = current[j + 1];
                    path[i, j] = TextDiffKind.Added;
                }
            }
            (current, next) = (next, current);
        }

        int a = 0, b = 0;
        while (a < left.Count || b < right.Count)
        {
            if (b == right.Count || (a < left.Count && path[a, b] == TextDiffKind.Removed))
                rows.Add(TextDiffRow.FromLine(left[a++]));
            else if (a == left.Count || path[a, b] == TextDiffKind.Added)
                rows.Add(TextDiffRow.FromLine(right[b++]));
            else
            {
                var before = left[a++];
                var after = right[b++];
                rows.Add(new(before, after, granularity == DiffGranularity.Line ? [] : Refine(before.Text, after.Text)));
            }
        }
    }

    private static HashSet<int> Bigrams(string text)
    {
        // Ignore outer indentation only for pairing. Display always uses the originals.
        var content = text.AsSpan().Trim();
        var result = new HashSet<int>();
        for (int i = 1; i < content.Length; i++)
            result.Add((content[i - 1] << 16) | content[i]);
        if (content.Length == 1) result.Add(content[0]);
        return result;
    }

    private static double Similarity(HashSet<int> left, HashSet<int> right)
    {
        if (left.Count == 0 || right.Count == 0) return 0;
        int common = left.Count <= right.Count ? left.Count(right.Contains) : right.Count(left.Contains);
        return 2d * common / (left.Count + right.Count);
    }

    private static double CommonEdges(string left, string right)
    {
        var a = left.AsSpan().Trim();
        var b = right.AsSpan().Trim();
        int length = Math.Min(a.Length, b.Length);
        if (length == 0) return 0;
        int prefix = 0, suffix = 0;
        while (prefix < length && a[prefix] == b[prefix]) prefix++;
        while (suffix < length - prefix && a[^(suffix + 1)] == b[^(suffix + 1)]) suffix++;
        return 2d * (prefix + suffix) / (a.Length + b.Length);
    }

    private IReadOnlyList<TextDiffSegment> Refine(string before, string after)
    {
        var left = Tokens(before);
        var right = Tokens(after);
        int start = 0, endA = left.Count, endB = right.Count;
        while (start < endA && start < endB && left[start] == right[start]) start++;
        while (endA > start && endB > start && left[endA - 1] == right[endB - 1])
        {
            endA--;
            endB--;
        }
        int n = endA - start, m = endB - start;
        var segments = new List<TextDiffSegment>();
        if (start > 0) segments.Add(new(TextDiffKind.Unchanged, string.Concat(left.Take(start))));
        if (n == 0 || m == 0 || !TrySpend((n + 1L) * (m + 1L)))
        {
            if (n > 0) segments.Add(new(TextDiffKind.Removed, string.Concat(left.GetRange(start, n))));
            if (m > 0) segments.Add(new(TextDiffKind.Added, string.Concat(right.GetRange(start, m))));
        }
        else
        {
            var lengths = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
                for (int j = m - 1; j >= 0; j--)
                    lengths[i, j] = left[start + i] == right[start + j]
                        ? 1 + lengths[i + 1, j + 1]
                        : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);

            int a = 0, b = 0;
            var buffer = new StringBuilder();
            var kind = TextDiffKind.Unchanged;
            while (a < n || b < m)
            {
                TextDiffKind change;
                string token;
                if (a < n && b < m && left[start + a] == right[start + b])
                {
                    change = TextDiffKind.Unchanged;
                    token = left[start + a++];
                    b++;
                }
                else if (a < n && (b == m || lengths[a + 1, b] >= lengths[a, b + 1]))
                {
                    change = TextDiffKind.Removed;
                    token = left[start + a++];
                }
                else
                {
                    change = TextDiffKind.Added;
                    token = right[start + b++];
                }
                if (kind != change && buffer.Length > 0)
                {
                    segments.Add(new(kind, buffer.ToString()));
                    buffer.Clear();
                }
                kind = change;
                buffer.Append(token);
            }
            segments.Add(new(kind, buffer.ToString()));
        }
        if (endA < left.Count) segments.Add(new(TextDiffKind.Unchanged, string.Concat(left.Skip(endA))));
        return segments;
    }

    private List<string> Tokens(string text)
    {
        var tokens = new List<string>();
        int start = 0;
        int previous = -1;
        var elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            int index = elements.ElementIndex;
            int kind = 0;
            if (granularity == DiffGranularity.Word && Rune.TryGetRuneAt(text, index, out var rune))
            {
                if (Rune.IsLetterOrDigit(rune)) kind = 1;
                else if (Rune.IsWhiteSpace(rune)) kind = 2;
            }
            if (index > 0 && (kind == 0 || kind != previous))
            {
                tokens.Add(text[start..index]);
                start = index;
            }
            previous = kind;
        }
        if (start < text.Length) tokens.Add(text[start..]);
        return tokens;
    }
}
