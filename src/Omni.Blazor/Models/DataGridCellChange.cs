namespace Omni.Blazor.Models;

/// <summary>A proposed text value. The consumer owns validation, conversion and persistence.</summary>
public sealed record DataGridCellChange<TItem>(
    TItem Item, int Row, int Column, string? PropertyName, string Text);
