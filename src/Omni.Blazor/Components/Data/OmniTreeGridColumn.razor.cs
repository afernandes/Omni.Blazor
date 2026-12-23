using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGridColumn<TItem>
{
    [CascadingParameter] internal OmniTreeGrid<TItem>? Parent { get; set; }

    /// <summary>Stable identifier for filtering, sorting and layouts. Defaults to Title for existing grids.</summary>
    [Parameter] public string? ColumnId { get; set; }

    internal string Identity => string.IsNullOrWhiteSpace(ColumnId) ? Title ?? string.Empty : ColumnId;

    /// <summary>Typed editor used by the analysis panel. Supply matching raw values through Property.</summary>
    [Parameter] public ColumnFilterType FilterType { get; set; }

    /// <summary>Allowed values for a Select filter.</summary>
    [Parameter] public IReadOnlyList<object> FilterOptions { get; set; } = [];

    /// <summary>Optional category for the searchable column picker.</summary>
    [Parameter] public string? Category { get; set; }

    /// <summary>Column header text.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>CSS width such as <c>240px</c> or <c>30%</c>.</summary>
    [Parameter] public string? Width { get; set; }

    /// <summary>Raw value selector used by the default cell renderer.</summary>
    [Parameter] public Func<TItem, object?>? Property { get; set; }

    /// <summary>Text selector overriding <see cref="Property"/> formatting.</summary>
    [Parameter] public Func<TItem, string?>? TextSelector { get; set; }

    /// <summary>Custom cell template receiving the row item.</summary>
    [Parameter] public RenderFragment<TItem>? Template { get; set; }

    /// <summary>Copy this field from the second row into the first and return the merged row.</summary>
    [Parameter] public Func<TItem, TItem, TItem>? MergeField { get; set; }

    /// <summary>Inline editor bound to an independent copy of the item.</summary>
    [Parameter] public RenderFragment<TItem>? EditTemplate { get; set; }

    /// <summary>Marks this column as the hierarchy indentation/expansion anchor.</summary>
    [Parameter] public bool IsHierarchyAnchor { get; set; }

    /// <summary>Horizontal cell alignment.</summary>
    [Parameter] public TreeGridColumnAlign Align { get; set; }

    protected override void OnInitialized() => Parent?.Register(this);

    public void Dispose()
    {
        Parent?.Unregister(this);
        GC.SuppressFinalize(this);
    }

    internal string? GetText(TItem item)
    {
        if (TextSelector is not null) return TextSelector(item);
        return Property?.Invoke(item)?.ToString();
    }

    internal string AlignmentClass => Align switch
    {
        TreeGridColumnAlign.Center => "omni-tree-grid-align-center",
        TreeGridColumnAlign.End => "omni-tree-grid-align-end",
        _ => "omni-tree-grid-align-start"
    };
}
