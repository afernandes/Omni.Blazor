namespace Omni.Blazor.Models;

/// <summary>Relationship between a line and the compared text.</summary>
public enum TextDiffKind
{
    /// <summary>The line appears in both versions.</summary>
    Unchanged,
    /// <summary>The line was added in the new version.</summary>
    Added,
    /// <summary>The line was removed from the old version.</summary>
    Removed,
    /// <summary>A corresponding line exists on both sides, with changed content.</summary>
    Modified
}
