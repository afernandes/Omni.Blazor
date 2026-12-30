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

    /// <summary>Emphasize matching display text in standard rows, including the active keyboard match in a single-choice list.</summary>
    public bool HighlightMatches { get; init; }

    /// <summary>Higher scores take priority for local suggestions and keyboard matches. Ties keep source order.</summary>
    public Func<TItem, string, int>? Relevance { get; init; }

    internal IEnumerable<TItem> Filter(IEnumerable<TItem> items, string term, CompareInfo culture, Func<TItem, string> label)
    {
        var matches = items.Where(item => Matches(item, term, culture, label));
        return Relevance is null ? matches : matches.OrderByDescending(item => Relevance(item, term));
    }

    internal static OptionSearch<TItem> Prefix { get; } = new() { Mode = OptionMatchMode.StartsWith };
    internal static OptionSearch<TItem> Default { get; } = new();

    internal bool Matches(TItem item, string term, CompareInfo culture, Func<TItem, string> label)
    {
        if (Fields is null) return MatchesText(label(item), term, culture);
        foreach (var field in Fields(item))
            if (field is not null && MatchesText(field, term, culture)) return true;
        return false;
    }

    internal CompareOptions Flags => (MatchCase ? CompareOptions.None : CompareOptions.IgnoreCase)
        | (MatchAccents ? CompareOptions.None : CompareOptions.IgnoreNonSpace);

    internal bool MatchesText(string text, string term, CompareInfo culture)
    {
        var flags = Flags;
        return Mode switch
        {
            OptionMatchMode.StartsWith => culture.IsPrefix(text, term, flags),
            OptionMatchMode.EndsWith => culture.IsSuffix(text, term, flags),
            OptionMatchMode.Exact => culture.Compare(text, term, flags) == 0,
            _ => culture.IndexOf(text, term, flags) >= 0
        };
    }
}
