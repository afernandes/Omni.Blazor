using System.Globalization;

namespace Omni.Blazor.Models;

/// <summary>Culture-aware local filtering. Remote providers receive the original trimmed query.</summary>
public sealed record OptionSearch<TItem>
{
    /// <summary>Fields searched independently. When omitted only the display text is searched.</summary>
    public Func<TItem, IEnumerable<string?>>? Fields { get; init; }

    /// <summary>Comparison operator applied to each field.</summary>
    public OptionMatchMode Mode { get; init; }

    /// <summary>Require matching accents.</summary>
    public bool MatchAccents { get; init; }

    /// <summary>Require matching letter case.</summary>
    public bool MatchCase { get; init; }

    internal static OptionSearch<TItem> Default { get; } = new();

    internal bool Matches(TItem item, string term, CompareInfo culture, Func<TItem, string> label)
    {
        if (Fields is null) return MatchesText(label(item), term, culture);
        foreach (var field in Fields(item))
            if (field is not null && MatchesText(field, term, culture)) return true;
        return false;
    }

    internal bool MatchesText(string text, string term, CompareInfo culture)
    {
        var flags = (MatchCase ? CompareOptions.None : CompareOptions.IgnoreCase)
            | (MatchAccents ? CompareOptions.None : CompareOptions.IgnoreNonSpace);
        return Mode switch
        {
            OptionMatchMode.StartsWith => culture.IsPrefix(text, term, flags),
            OptionMatchMode.EndsWith => culture.IsSuffix(text, term, flags),
            OptionMatchMode.Exact => culture.Compare(text, term, flags) == 0,
            _ => culture.IndexOf(text, term, flags) >= 0
        };
    }
}
