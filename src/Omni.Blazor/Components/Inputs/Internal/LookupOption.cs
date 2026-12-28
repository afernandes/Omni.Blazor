namespace Omni.Blazor.Components;

internal sealed record LookupOption<TItem, TValue>(TValue Key, TItem? Item) where TItem : class;
