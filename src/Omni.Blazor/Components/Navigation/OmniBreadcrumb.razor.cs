using Microsoft.AspNetCore.Components;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniBreadcrumb
{
    public record Item(string Text, string? Path = null);

    /// <summary>Ordered trail of crumbs; each Item is a Text plus an optional Path (link). The last item renders as the current page.</summary>
    [Parameter] public IEnumerable<Item>? Items { get; set; }

    /// <summary>Collapse intermediate levels into a disclosure when the trail is narrower than 32rem.</summary>
    [Parameter] public bool Compact { get; set; }

    /// <summary>Accessible name for the collapsed trail disclosure.</summary>
    [Parameter] public string? OverflowLabel { get; set; }

    private bool _open;

    private string RootCss => CssBuilder.Default("omni-breadcrumb")
        .AddClass("omni-breadcrumb-compact", Compact)
        .AddClass(Class)
        .Build();
}
