using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

internal sealed record TextDiffSegment(TextDiffKind Kind, string Text, string? AfterText = null);
