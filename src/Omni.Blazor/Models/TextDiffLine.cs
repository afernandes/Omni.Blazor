namespace Omni.Blazor.Models;

/// <summary>One encoded-text diff line with original and resulting line numbers.</summary>
public sealed record TextDiffLine(TextDiffKind Kind, string Text, int? BeforeLine, int? AfterLine);
