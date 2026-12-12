using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniRating
{
    // Value / ValueChanged / ValueExpression / Required / Validation /
    // OnlyValidateIfDirty / Disabled / ReadOnly herdados de FormComponent<double>.

    /// <summary>Quantidade total de estrelas. Default 5.</summary>
    [Parameter] public int Max { get; set; } = 5;

    /// <summary>Permite valores fracionados (X.5). Hover na metade esquerda da estrela.</summary>
    [Parameter] public bool HalfStep { get; set; }

    /// <summary>Clique na estrela já selecionada limpa o valor (volta a 0). Default false.</summary>
    [Parameter] public bool AllowClear { get; set; }

    /// <summary>Mostra o valor numérico ao lado das estrelas.</summary>
    [Parameter] public bool ShowValue { get; set; }

    /// <summary>Tamanho do ícone das estrelas.</summary>
    [Parameter] public ComponentSize Size { get; set; } = ComponentSize.Md;

    /// <summary>Cor accent override (qualquer CSS color). Default <c>--omni-warn</c> (dourado).</summary>
    [Parameter] public string? Color { get; set; }

    /// <summary>Nome do ícone para estado vazio. Default <c>star</c>.</summary>
    [Parameter] public string EmptyIconName { get; set; } = "star";

    /// <summary>Nome do ícone para estado preenchido. Default <c>star</c> (mesmo ícone, cor diferente).</summary>
    [Parameter] public string FullIconName { get; set; } = "star";

    /// <summary>Formatador customizado do label numérico. Default <c>v.ToString("0.#")</c>.</summary>
    [Parameter] public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>aria-label customizado.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    private double? _hoverValue;

    private string RootCss => CssBuilder.Default("omni-rating")
        .AddClass(Size switch
        {
            ComponentSize.Sm => "omni-rating-sm",
            ComponentSize.Lg => "omni-rating-lg",
            ComponentSize.Xl => "omni-rating-xl",
            _ => "omni-rating-md",
        })
        .AddClass("omni-rating-readonly", ReadOnly)
        .AddClass("omni-rating-disabled", Disabled)
        .AddClass("omni-rating-custom-color", !string.IsNullOrEmpty(Color))
        .AddClass(Class)
        .Build();

    private ComponentSize IconSize => Size switch
    {
        ComponentSize.Sm => ComponentSize.Sm,
        ComponentSize.Lg => ComponentSize.Md,
        ComponentSize.Xl => ComponentSize.Lg,
        _ => ComponentSize.Sm,
    };

    private string StarCss(bool full, bool half) => CssBuilder.Default("omni-rating-star")
        .AddClass("omni-rating-star-on", full)
        .AddClass("omni-rating-star-half-on", half)
        .Build();

    private string FormatValue(double v)
        => ValueFormatter is not null ? ValueFormatter(v) : v.ToString("0.#", FormattingCulture);

    private static string F(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

    // ─── Interaction ──────────────────────────────────────────────────────

    private void OnStarHover(int idx, bool half)
    {
        if (ReadOnly || Disabled) return;
        _hoverValue = half ? idx + 0.5 : idx + 1.0;
        StateHasChanged();
    }

    private void OnStarMouseMove(MouseEventArgs e, int idx)
    {
        if (ReadOnly || Disabled || !HalfStep) return;
        // Decide se está na metade esquerda (half) ou direita (full) da estrela.
        // OffsetX > metade da largura do span = full; else = half.
        var target = (e as MouseEventArgs);
        // OffsetX isn't reliably available via Blazor. Use ClientX vs target rect would require JS.
        // Fallback simples: usar a posição via OffsetX se disponível (não confiável no Blazor).
        // Aqui apenas atualizamos para full se mouse já passou da metade conceitual;
        // refinamento via JS é uma melhoria futura.
        _hoverValue = idx + 1.0;
        StateHasChanged();
    }

    private async Task OnStarClick(MouseEventArgs e, int idx)
    {
        if (ReadOnly || Disabled) return;
        var newValue = _hoverValue ?? (idx + 1.0);
        if (AllowClear && Math.Abs(newValue - Value) < 1e-9)
        {
            newValue = 0;
        }
        await SetAsync(newValue);
    }

    private void OnMouseLeave(MouseEventArgs _)
    {
        if (_hoverValue is null) return;
        _hoverValue = null;
        StateHasChanged();
    }

    private async Task OnKey(KeyboardEventArgs e)
    {
        if (ReadOnly || Disabled) return;
        var step = HalfStep ? 0.5 : 1.0;
        double? newValue = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" => Math.Max(0, Value - step),
            "ArrowRight" or "ArrowUp" => Math.Min(Max, Value + step),
            "Home" => 0,
            "End" => Max,
            _ when int.TryParse(e.Key, out var n) && n >= 0 && n <= Max => n,
            _ => null,
        };
        if (newValue is null) return;
        await SetAsync(newValue.Value);
    }

    private async Task SetAsync(double v)
    {
        if (Math.Abs(v - Value) < 1e-9) return;
        // SetValueAsync (de FormComponent) cuida de: atribuição, ValueChanged,
        // EditContext.NotifyFieldChanged, dispatch do Validation delegate.
        await SetValueAsync(v);
        StateHasChanged();
    }
}
