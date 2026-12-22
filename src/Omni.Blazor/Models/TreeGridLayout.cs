namespace Omni.Blazor.Models;

/// <summary>Serializable view of stable keys and ordered visible column titles. No row data is stored.</summary>
public sealed record TreeGridLayout(string[] ExpandedKeys, string? SelectedKey, string[] Columns)
{
    /// <summary>Current format. Version zero denotes unversioned layouts stored before versioning.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Serialized schema version. Unknown versions are rejected before applying any settings.</summary>
    public int Version { get; init; }

    /// <summary>Apply this named presentation automatically on first load.</summary>
    public bool IsDefault { get; init; }

    /// <summary>Hidden fields retained in the column order.</summary>
    public string[] HiddenColumns { get; init => field = value ?? []; } = [];

    /// <summary>Ordered sibling sort rules. Empty for legacy layouts.</summary>
    public SortDescriptor[] Sorts { get; init => field = value ?? []; } = [];

    /// <summary>Ordered grouping fields in a manual snapshot or named view.</summary>
    public string[] GroupColumns { get; init => field = value ?? []; } = [];

    /// <summary>Explicit column widths in pixels by stable title.</summary>
    public Dictionary<string, int> Widths { get; init; } = new(StringComparer.Ordinal);

    /// <summary>Number of leading sticky columns.</summary>
    public int FrozenColumns { get; init; }
}
