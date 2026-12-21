namespace Omni.Blazor.Models;

/// <summary>Conditional display for a data cell. BarPercent is clamped to 0–100. Indicator is visible text.</summary>
public sealed record GridCellFormat(GridTone Tone = GridTone.Neutral, decimal? BarPercent = null, string? Indicator = null);
