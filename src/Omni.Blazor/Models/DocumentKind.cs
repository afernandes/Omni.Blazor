namespace Omni.Blazor.Models;

/// <summary>Document presentation supported by the viewer.</summary>
public enum DocumentKind
{
    /// <summary>Plain text rendered with HTML encoding.</summary>
    Text,
    /// <summary>Browser-supported image resource.</summary>
    Image,
    /// <summary>PDF rendered by the browser in a sandboxed frame; download remains available.</summary>
    Pdf
}
