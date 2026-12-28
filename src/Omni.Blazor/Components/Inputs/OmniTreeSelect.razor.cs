using Microsoft.AspNetCore.Components;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniTreeSelect<TValue> where TValue : notnull
{
    /// <summary>Root items for a data-bound tree. Nodes must be assignable to TValue.</summary>
    [Parameter] public IEnumerable<TValue>? Data { get; set; }

    /// <summary>Inline OmniTreeItem nodes with typed values, or OmniTreeLevel definitions.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Propagate checks to descendants.</summary>
    [Parameter] public bool AllowCheckChildren { get; set; } = true;

    /// <summary>Check a parent when all its descendants are checked.</summary>
    [Parameter] public bool AllowCheckParents { get; set; } = true;

    private string RootCss => CssBuilder.Default("omni-tree-select").AddClass(Class).Build();

    private Task OnCheckedAsync(IEnumerable<object> values) =>
        Disabled || ReadOnly ? Task.CompletedTask : SetValueAsync(values.Cast<TValue>().ToArray());
}
