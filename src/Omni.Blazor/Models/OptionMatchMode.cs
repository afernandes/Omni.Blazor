namespace Omni.Blazor.Models;

/// <summary>How a local search term is compared with each option field.</summary>
public enum OptionMatchMode
{
    /// <summary>Match any substring.</summary>
    Contains,
    /// <summary>Match the beginning of a field.</summary>
    StartsWith,
    /// <summary>Match the end of a field.</summary>
    EndsWith,
    /// <summary>Match an entire field.</summary>
    Exact
}
