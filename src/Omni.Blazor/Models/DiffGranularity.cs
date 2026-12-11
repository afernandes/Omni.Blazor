namespace Omni.Blazor.Models;

/// <summary>Unit used to highlight differences within paired lines.</summary>
public enum DiffGranularity
{
    /// <summary>Highlight complete lines.</summary>
    Line,
    /// <summary>Highlight words and preserve punctuation and whitespace.</summary>
    Word,
    /// <summary>Highlight Unicode text elements (grapheme clusters).</summary>
    Character
}
