using Microsoft.AspNetCore.Components;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniBreadcrumb
{
    public record Item(string Text, string? Path = null);

    /// <summary>Ordered trail of crumbs; each Item is a Text plus an optional Path (link). The last item renders as the current page.</summary>
    [Parameter] public IEnumerable<Item>? Items { get; set; }

    private string RootCss => CssBuilder.Default("omni-breadcrumb")
        .AddClass(Class)
        .Build();
}
