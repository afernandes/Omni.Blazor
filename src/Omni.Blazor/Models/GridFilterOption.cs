namespace Omni.Blazor.Models;

/// <summary>One distinct key and the number of matching records before paging. Use a stable non-null key.</summary>
public sealed record GridFilterOption(object Key, int Count, string? Label = null);
