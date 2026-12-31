using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniMenuItem
{
    /// <summary>Label text (ignored when <c>ChildContent</c> is supplied).</summary>
    [Parameter] public string? Text { get; set; }
    /// <summary>Optional leading icon name.</summary>
    [Parameter] public string? Icon { get; set; }
    /// <summary>Optional keyboard-shortcut hint shown trailing (e.g. <c>"⌘D"</c>), rendered as a kbd.</summary>
    [Parameter] public string? Shortcut { get; set; }
    /// <summary>Optional secondary description rendered below the label.</summary>
    [Parameter] public string? Description { get; set; }
    /// <summary>Styles the item as a destructive action (danger color). Default <c>false</c>.</summary>
    [Parameter] public bool IsDanger { get; set; }
    /// <summary>Disables the item (no click, dimmed). Default <c>false</c>.</summary>
    [Parameter] public bool Disabled { get; set; }
    /// <summary>Raised when the item is clicked (suppressed while <see cref="Disabled"/>).</summary>
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }

    private string RootCss => CssBuilder.Default("omni-menu-item")
        .AddClass("omni-menu-item-danger", IsDanger)
        .AddClass(Class)
        .Build();

    private string? AccessibleLabel => ChildContent is null && !string.IsNullOrWhiteSpace(Text)
        ? string.Join(" ", new[] { Text, Description, Shortcut }.Where(value => !string.IsNullOrWhiteSpace(value)))
        : null;

    private bool _executing;

    private async Task HandleClickAsync(MouseEventArgs args)
    {
        if (Disabled || HasBranch || _executing || !OnClick.HasDelegate) return;
        _executing = true;
        try
        {
            await OnClick.InvokeAsync(args);
        }
        finally
        {
            _executing = false;
        }
    }

    /// <summary>Nested OmniMenuItem commands opened by click or the forward arrow. Replaces OnClick when present.</summary>
    [Parameter] public RenderFragment? Submenu { get; set; }

    private bool HasBranch => Submenu is not null && !Disabled;
    private string BranchId => $"{Id}-submenu";
}
