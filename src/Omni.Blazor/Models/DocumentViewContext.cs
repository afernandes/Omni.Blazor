namespace Omni.Blazor.Models;

/// <summary>Document and zoom percentage for a custom viewer.</summary>
public sealed record DocumentViewContext(DocumentSource Document, int ZoomPercent);
