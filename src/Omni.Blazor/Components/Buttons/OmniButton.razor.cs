using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniButton
{
    /// <summary>Label text, rendered when no <c>ChildContent</c> is provided.</summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>Name of the leading <c>OmniIcon</c> shown before the label.</summary>
    [Parameter] public string? Icon { get; set; }

    /// <summary>Name of the trailing <c>OmniIcon</c> shown after the label.</summary>
    [Parameter] public string? TrailingIcon { get; set; }

    /// <summary>Visual variant (Primary/Ghost/Danger/Link). Default <c>Default</c>.</summary>
    [Parameter] public ButtonVariant Variant { get; set; } = ButtonVariant.Default;

    /// <summary>Button size (Sm/Md/Lg/Xl). Default <c>Md</c>.</summary>
    [Parameter] public ComponentSize Size { get; set; } = ComponentSize.Md;

    /// <summary>Renders a square icon-only button (no label spacing). Default <c>false</c>.</summary>
    [Parameter] public bool IconOnly { get; set; }

    /// <summary>Stretches the button to full container width. Default <c>false</c>.</summary>
    [Parameter] public bool Block { get; set; }

    /// <summary>Disables the button (also disabled while <c>Loading</c>). Default <c>false</c>.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>The native <c>type</c> attribute (button/submit/reset). Default <c>"button"</c>.</summary>
    [Parameter] public string Type { get; set; } = "button";

    /// <summary>Click handler; not invoked while <c>Disabled</c> or <c>Loading</c>.</summary>
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>
    /// When true, renders an inline <c>OmniSpinner</c> in place of the leading icon,
    /// disables click and sets <c>aria-busy="true"</c>. Width is preserved so the
    /// surrounding layout doesn't shift.
    /// </summary>
    [Parameter] public bool Loading { get; set; }

    /// <summary>Optional alternate label shown while <c>Loading</c> is true.</summary>
    [Parameter] public string? LoadingText { get; set; }

    private ElementReference _el;
    private string TypeAttr => Type;

    private string RootCss => CssBuilder.Default("omni-btn")
        .AddClass(Variant switch
        {
            ButtonVariant.Primary => "omni-btn-primary",
            ButtonVariant.Ghost => "omni-btn-ghost",
            ButtonVariant.Danger => "omni-btn-danger",
            ButtonVariant.Link => "omni-btn-link",
            _ => null
        })
        .AddClass(Size switch
        {
            ComponentSize.Sm => "omni-btn-sm",
            ComponentSize.Lg => "omni-btn-lg",
            ComponentSize.Xl => "omni-btn-xl",
            _ => "omni-btn-md"
        })
        .AddClass("omni-btn-icon", IconOnly)
        .AddClass("omni-btn-block", Block)
        .AddClass("omni-btn-loading", Loading)
        .AddClass(Class)
        .Build();

    private ComponentSize IconSize => Size switch
    {
        ComponentSize.Sm => ComponentSize.Sm,
        ComponentSize.Lg => ComponentSize.Md,
        ComponentSize.Xl => ComponentSize.Lg,
        _ => ComponentSize.Sm
    };

    protected override void OnAfterRender(bool firstRender) => Element = _el;

    private Task HandleClickAsync(MouseEventArgs args)
    {
        if (Disabled || Loading || !OnClick.HasDelegate) return Task.CompletedTask;
        return ButtonActivation.Invoke(_el, OnClick, args);
    }
}
