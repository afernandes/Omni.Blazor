using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniLink
{
    /// <summary>Optional button appearance. Replaces Variant and Underline without changing anchor semantics.</summary>
    [Parameter] public ButtonVariant? ButtonStyle { get; set; }

    /// <summary>Size applied when ButtonStyle is specified. Defaults to Md.</summary>
    [Parameter] public ComponentSize ButtonSize { get; set; } = ComponentSize.Md;

    /// <summary>URL/path de destino. Para click handler puro sem navegação, use <c>OnClick</c>.</summary>
    [Parameter] public string? Href { get; set; }

    /// <summary>Texto do link. Ignorado quando ChildContent é definido.</summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>Ícone antes do texto.</summary>
    [Parameter] public string? Icon { get; set; }

    /// <summary>Ícone após o texto.</summary>
    [Parameter] public string? TrailingIcon { get; set; }

    /// <summary>Variante visual: Default (accent), Muted (fg-soft), Danger.</summary>
    [Parameter] public LinkVariant Variant { get; set; } = LinkVariant.Default;

    /// <summary>Atributo <c>target</c> da tag <c>a</c>. <c>_blank</c> ativa <c>rel="noopener noreferrer"</c> automaticamente.</summary>
    [Parameter] public string? Target { get; set; }

    /// <summary>Mostra ícone de "external-link" automaticamente quando <c>Target="_blank"</c>. Default true.</summary>
    [Parameter] public bool ShowExternalIcon { get; set; } = true;

    /// <summary>Sublinha o texto. Default false (sublinha só no hover).</summary>
    [Parameter] public bool Underline { get; set; }

    /// <summary>Estado desabilitado — renderiza como span sem href.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>Callback opcional. Quando definido, previne navegação default (href é só para fallback de a11y).</summary>
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }

    private bool IsExternal => string.Equals(Target, "_blank", StringComparison.OrdinalIgnoreCase);

    private string? Rel => IsExternal ? "noopener noreferrer" : null;

    private string RootCss => ButtonStyle is { } style
        ? ButtonCss.Create(style, ButtonSize)
            .AddClass("omni-link-disabled", Disabled)
            .AddClass(Class)
            .Build()
        : LinkCss;

    private string LinkCss => CssBuilder.Default("omni-link")
        .AddClass(Variant switch
        {
            LinkVariant.Muted => "omni-link-muted",
            LinkVariant.Danger => "omni-link-danger",
            _ => "omni-link-default",
        })
        .AddClass("omni-link-underline", Underline)
        .AddClass("omni-link-disabled", Disabled)
        .AddClass(Class)
        .Build();

    private async Task HandleClickAsync(MouseEventArgs args)
    {
        if (Disabled) return;
        if (OnClick.HasDelegate) await OnClick.InvokeAsync(args);
    }
}
