namespace Omni.Blazor.Models;

/// <summary>Position of a shared virtual keyboard.</summary>
public enum VirtualKeyboardPlacement
{
    /// <summary>Always visible in the document flow.</summary>
    Inline,
    /// <summary>Docked at the bottom of the viewport.</summary>
    Bottom,
    /// <summary>Docked at the top of the viewport.</summary>
    Top,
    /// <summary>Anchored above or below the focused field.</summary>
    Auto
}
