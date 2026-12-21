namespace Omni.Blazor.Models;

/// <summary>Serializable view of stable keys and ordered visible column titles. No row data is stored.</summary>
public sealed record TreeGridLayout(string[] ExpandedKeys, string? SelectedKey, string[] Columns);
