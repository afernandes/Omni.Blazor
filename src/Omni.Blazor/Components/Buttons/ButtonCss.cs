using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

internal static class ButtonCss
{
    internal static CssBuilder Create(ButtonVariant variant, ComponentSize size) =>
        CssBuilder.Default("omni-btn")
        .AddClass(variant switch
        {
            ButtonVariant.Primary => "omni-btn-primary",
            ButtonVariant.Ghost => "omni-btn-ghost",
            ButtonVariant.Danger => "omni-btn-danger",
            ButtonVariant.Link => "omni-btn-link",
            _ => null
        })
        .AddClass(size switch
        {
            ComponentSize.Sm => "omni-btn-sm",
            ComponentSize.Lg => "omni-btn-lg",
            ComponentSize.Xl => "omni-btn-xl",
            _ => "omni-btn-md"
        });
}
