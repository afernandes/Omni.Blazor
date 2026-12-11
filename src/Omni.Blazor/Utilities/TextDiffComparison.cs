using Omni.Blazor.Models;
using System.Text.RegularExpressions;

namespace Omni.Blazor.Utilities;

internal readonly record struct TextDiffComparison(DiffWhitespaceMode Whitespace, bool IgnoreCase)
{
    internal string Key(string line)
    {
        string key = Whitespace switch
        {
            DiffWhitespaceMode.NormalizeRuns => Regex.Replace(line.Trim(), @"\s+", " "),
            DiffWhitespaceMode.TrimEdges => line.Trim(),
            _ => line
        };
        return IgnoreCase ? key.ToUpperInvariant() : key;
    }

    internal bool TokensEqual(string left, string right) =>
        string.Equals(left, right, IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
        || (Whitespace == DiffWhitespaceMode.NormalizeRuns
            && string.IsNullOrWhiteSpace(left) && string.IsNullOrWhiteSpace(right));
}
