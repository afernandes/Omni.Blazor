using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniListBox<TValue> : IAsyncDisposable
{
    /// <summary>Compares bound values for selection. Defaults to the type's equality comparer.</summary>
    [Parameter] public IEqualityComparer<TValue>? ValueComparer { get; set; }

    private IEqualityComparer<TValue> Comparer => ValueComparer ?? EqualityComparer<TValue>.Default;

    protected override bool IsSameValue(TValue? current, TValue? next) => Comparer.Equals(current, next);

    [Inject] private IOmniInputsJsModule Inputs { get; set; } = default!;
    private readonly ElementRegistration _keys = new();
    private ElementReference _choiceRoot;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender) await _keys.AttachAsync(Inputs, "mountChoiceKeys", _choiceRoot);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        Dispose();
        await _keys.DisposeAsync();
    }

    /// <summary>Itens a renderizar.</summary>
    [Parameter] public IEnumerable<TValue>? Items { get; set; }

    // Value (single-select) / ValueChanged / ValueExpression / Required /
    // Validation / OnlyValidateIfDirty / Disabled herdados de FormComponent<TValue>.

    /// <summary>Extrai o valor de bind de cada item. Default = o próprio item (identidade).</summary>
    [Parameter] public Func<TValue?, TValue?>? ValueSelector { get; set; }
    /// <summary>Texto principal de cada item. Default = <c>item.ToString()</c>.</summary>
    [Parameter] public Func<TValue?, string>? TextSelector { get; set; }
    /// <summary>Texto auxiliar opcional abaixo do label de cada item.</summary>
    [Parameter] public Func<TValue?, string?>? DescriptionSelector { get; set; }
    /// <summary>Nome do ícone exibido à esquerda de cada item. Default = sem ícone.</summary>
    [Parameter] public Func<TValue?, string?>? IconSelector { get; set; }
    /// <summary>Item-by-item: retorne true para desabilitar este item específico.</summary>
    [Parameter] public Func<TValue?, bool>? DisabledSelector { get; set; }

    /// <summary>Altura máxima (CSS). Default <c>240px</c>. Quando excede, scroll vertical.</summary>
    [Parameter] public string MaxHeight { get; set; } = "240px";

    // Disabled herdado de FormComponent<TValue>.

    /// <summary>aria-label do listbox.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    private int _focusedIndex = -1;
    private IReadOnlyList<TValue> Options => Items as IReadOnlyList<TValue> ?? Items?.ToArray() ?? [];
    private string OptionId(int index) => $"{Id}-option-{index}";

    private string RootCss => CssBuilder.Default("omni-listbox")
        .AddClass("omni-listbox-single")
        .AddClass("omni-listbox-disabled", Disabled)
        .AddClass("omni-invalid", IsInvalid)
        .AddClass(Class)
        .Build();

    private string RootStyle => $"max-height:{MaxHeight};" + (Style ?? "");

    private string ItemCss(bool selected, bool itemDisabled, bool focused) =>
        CssBuilder.Default("omni-listbox-item")
            .AddClass("omni-listbox-item-selected", selected)
            .AddClass("omni-listbox-item-disabled", itemDisabled)
            .AddClass("omni-listbox-item-focused", focused)
            .Build();

    private bool IsSelected(TValue? v) =>
        v is not null && Comparer.Equals(Value, v);

    private async Task OnItemClickAsync(TValue? v, bool itemDisabled, int idx)
    {
        if (ReadOnly || itemDisabled || v is null) return;
        _focusedIndex = idx;
        await SelectAsync(v);
    }

    // SetValueAsync (de FormComponent) integra com EditContext + Validation.
    private Task SelectAsync(TValue v) =>
        Comparer.Equals(Value, v) ? Task.CompletedTask : SetValueAsync(v);

    private async Task OnKey(KeyboardEventArgs e)
    {
        if (Disabled || Items is null || e.IsComposing || e.AltKey || e.CtrlKey || e.MetaKey) return;
        var arr = Options;
        if (arr.Count == 0) return;

        switch (e.Key)
        {
            case "ArrowDown":
                _focusedIndex = Math.Min(arr.Count - 1, _focusedIndex + 1);
                break;
            case "ArrowUp":
                _focusedIndex = Math.Clamp(_focusedIndex - 1, 0, arr.Count - 1);
                break;
            case "Home":
                _focusedIndex = 0;
                break;
            case "End":
                _focusedIndex = arr.Count - 1;
                break;
            case "Enter":
            case " ":
                if (!ReadOnly && _focusedIndex >= 0 && _focusedIndex < arr.Count)
                {
                    var item = arr[_focusedIndex];
                    // Default ValueSelector = identity (mesma regra do click handler).
                    var v = ValueSelector is not null ? ValueSelector(item) : item;
                    var itemDisabled = DisabledSelector is not null && DisabledSelector(item);
                    if (!itemDisabled && v is not null) await SelectAsync(v);
                }
                break;
            default:
                return;
        }
        StateHasChanged();
    }
}
