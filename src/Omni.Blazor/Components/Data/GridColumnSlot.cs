namespace Omni.Blazor.Components;

internal readonly record struct GridColumnSlot<TItem>(
    OmniDataGridColumn<TItem>? Column, int Index, long GapWidth = 0);
