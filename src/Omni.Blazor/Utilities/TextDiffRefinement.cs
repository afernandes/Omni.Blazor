using System.Globalization;
using System.Text;
using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

/// <summary>Pairs similar lines inside a change block and refines only those pairs.</summary>
internal sealed class TextDiffRefinement(DiffGranularity granularity, int budget, TextDiffComparison comparison, bool reflow = false)
{
    private long _remaining = budget;

    internal IReadOnlyList<TextDiffRow> Build(IReadOnlyList<TextDiffRow> lines)
    {
        var rows = new List<TextDiffRow>(lines.Count);
        int index = 0;
        while (index < lines.Count)
        {
            if (lines[index].Kind == TextDiffKind.Unchanged)
            {
                rows.Add(lines[index++]);
                continue;
            }

            var removed = new List<TextDiffLine>();
            var added = new List<TextDiffLine>();
            while (index < lines.Count && lines[index].Kind != TextDiffKind.Unchanged)
            {
                var line = lines[index++];
                if (line.Before is { } before) removed.Add(before);
                else added.Add(line.After!);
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

        var leftKeys = left.Select(x => comparison.Key(x.Text)).ToArray();
        var leftProfiles = leftKeys.Select(Bigrams).ToArray();
        var rightKeys = right.Select(x => comparison.Key(x.Text)).ToArray();
        var rightProfiles = rightKeys.Select(Bigrams).ToArray();
        var path = new TextDiffKind[left.Count, right.Count];
        var next = new double[right.Count + 1];
        var current = new double[right.Count + 1];
        for (int i = left.Count - 1; i >= 0; i--)
        {
            for (int j = right.Count - 1; j >= 0; j--)
            {
                double score = Math.Max(Similarity(leftProfiles[i], rightProfiles[j]),
                    CommonEdges(leftKeys[i], rightKeys[j]));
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

    internal IReadOnlyList<TextDiffSegment> Refine(string before, string after)
    {
        var (leftStart, leftEnd) = ContentBounds(before);
        var (rightStart, rightEnd) = ContentBounds(after);
        var left = Tokens(before[leftStart..leftEnd]);
        var right = Tokens(after[rightStart..rightEnd]);
        // Keep the original tokens for rendering. Only comparison keys lose their line breaks.
        var leftKeys = reflow ? left.ConvertAll(FlowKey) : left;
        var rightKeys = reflow ? right.ConvertAll(FlowKey) : right;
        int start = 0, endA = left.Count, endB = right.Count;
        while (start < endA && start < endB && comparison.TokensEqual(leftKeys[start], rightKeys[start])) start++;
        while (endA > start && endB > start && comparison.TokensEqual(leftKeys[endA - 1], rightKeys[endB - 1]))
        {
            endA--;
            endB--;
        }
        int n = endA - start, m = endB - start;
        var segments = new List<TextDiffSegment>();
        AddCommon(before[..leftStart], after[..rightStart]);
        if (start > 0) AddCommon(string.Concat(left.Take(start)), string.Concat(right.Take(start)));
        if (n == 0 || m == 0 || !TrySpend((n + 1L) * (m + 1L)))
        {
            if (reflow && n > 0 && m > 0) throw new ArgumentOutOfRangeException(nameof(budget));
            if (n > 0) segments.Add(new(TextDiffKind.Removed, string.Concat(left.GetRange(start, n))));
            if (m > 0) segments.Add(new(TextDiffKind.Added, string.Concat(right.GetRange(start, m))));
        }
        else
        {
            var lengths = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
                for (int j = m - 1; j >= 0; j--)
                    lengths[i, j] = comparison.TokensEqual(leftKeys[start + i], rightKeys[start + j])
                        ? 1 + lengths[i + 1, j + 1]
                        : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);

            int a = 0, b = 0;
            var buffer = new StringBuilder();
            var updated = new StringBuilder();
            var kind = TextDiffKind.Unchanged;
            while (a < n || b < m)
            {
                TextDiffKind change;
                string token;
                string? equivalent = null;
                if (a < n && b < m && comparison.TokensEqual(leftKeys[start + a], rightKeys[start + b]))
                {
                    change = TextDiffKind.Unchanged;
                    token = left[start + a++];
                    equivalent = right[start + b++];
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
                    segments.Add(new(kind, buffer.ToString(), kind == TextDiffKind.Unchanged ? updated.ToString() : null));
                    buffer.Clear();
                    updated.Clear();
                }
                kind = change;
                buffer.Append(token);
                updated.Append(equivalent);
            }
            segments.Add(new(kind, buffer.ToString(), kind == TextDiffKind.Unchanged ? updated.ToString() : null));
        }
        AddCommon(string.Concat(left.Skip(endA)), string.Concat(right.Skip(endB)));
        AddCommon(before[leftEnd..], after[rightEnd..]);
        return segments;

        void AddCommon(string original, string updated)
        {
            if (original.Length != 0 || updated.Length != 0)
                segments.Add(new(TextDiffKind.Unchanged, original, updated));
        }
    }

    private (int Start, int End) ContentBounds(string text)
    {
        if (!reflow && comparison.Whitespace == DiffWhitespaceMode.Exact) return (0, text.Length);
        var span = text.AsSpan();
        int start = text.Length - span.TrimStart().Length;
        int end = Math.Max(start, span.TrimEnd().Length);
        if (comparison.Whitespace == DiffWhitespaceMode.Exact)
        {
            if (!span[..start].ContainsAny('\r', '\n')) start = 0;
            if (!span[end..].ContainsAny('\r', '\n')) end = text.Length;
        }
        return (start, end);
    }

    private static string FlowKey(string token) =>
        token.AsSpan().ContainsAny('\r', '\n') ? " " : token;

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
            if (Rune.TryGetRuneAt(text, index, out var rune))
            {
                if (granularity == DiffGranularity.Word && Rune.IsLetterOrDigit(rune)) kind = 1;
                else if ((granularity == DiffGranularity.Word || reflow || comparison.Whitespace == DiffWhitespaceMode.NormalizeRuns) && Rune.IsWhiteSpace(rune)) kind = 2;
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
