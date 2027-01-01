using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniMultiListBox<TValue> : IAsyncDisposable
{
    /// <summary>Maximum distinct values a user may select. Null means unlimited. Existing values are never truncated.</summary>
    [Parameter] public int? MaxSelectedItems { get; set; }

    /// <summary>Names consecutive option groups in source order. Group headers are not selectable.</summary>
    [Parameter] public Func<TValue, string?>? GroupSelector { get; set; }

    /// <summary>Custom visual group heading. The selector still supplies the accessible name.</summary>
    [Parameter] public RenderFragment<string>? GroupHeaderTemplate { get; set; }

    /// <summary>Non-interactive option content. Custom rows use sequential rendering.</summary>
    [Parameter] public RenderFragment<TValue>? ItemTemplate { get; set; }

    /// <summary>Compares bound values for selection. Defaults to the type's equality comparer.</summary>
    [Parameter] public IEqualityComparer<TValue>? ValueComparer { get; set; }

    private IEqualityComparer<TValue> Comparer => ValueComparer ?? EqualityComparer<TValue>.Default;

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

    /// <summary>Items to render.</summary>
    [Parameter] public IEnumerable<TValue>? Items { get; set; }

    // Value (the selected collection) / ValueChanged / ValueExpression / Required /
    // Validation / OnlyValidateIfDirty / Disabled come from
    // FormComponent<IEnumerable<TValue>> — the shared multi-value contract.

    /// <summary>Extracts each item's bound value. Default = the item itself (identity).</summary>
    [Parameter] public Func<TValue?, TValue?>? ValueSelector { get; set; }
    /// <summary>Primary text per item. Default = <c>item.ToString()</c>.</summary>
    [Parameter] public Func<TValue?, string>? TextSelector { get; set; }
    /// <summary>Optional secondary text under each item's label.</summary>
    [Parameter] public Func<TValue?, string?>? DescriptionSelector { get; set; }
    /// <summary>Icon name shown to the left of each item. Default = no icon.</summary>
    [Parameter] public Func<TValue?, string?>? IconSelector { get; set; }
    /// <summary>Per item: return true to disable that specific item.</summary>
    [Parameter] public Func<TValue?, bool>? DisabledSelector { get; set; }

    /// <summary>Max height (CSS). Default <c>240px</c>; scrolls vertically past it.</summary>
    [Parameter] public string MaxHeight { get; set; } = "240px";

    /// <summary>aria-label for the listbox.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    /// <summary>Optional inline formatting of the standard single-line label. ItemTemplate takes precedence.</summary>
    [Parameter] public RenderFragment<string>? LabelTemplate { get; set; }

    private RemoteOptionWindow<TValue>? Window => Items as RemoteOptionWindow<TValue>;
    private int _focusedIndex = -1;
    private IReadOnlyList<TValue> Options => Items as IReadOnlyList<TValue> ?? Items?.ToArray() ?? [];
    private string OptionId(int index) => $"{Id}-option-{index}";

    private string RootCss => CssBuilder.Default("omni-listbox")
        .AddClass("omni-listbox-multi")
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

    private int SelectionLimit => Math.Max(0, MaxSelectedItems ?? int.MaxValue);

    private Task ToggleVisibleAsync()
    {
        var visible = new HashSet<TValue>(Comparer);
        var next = Value?.ToList() ?? [];
        var selected = next.ToHashSet(Comparer);
        var originalCount = next.Count;
        foreach (var item in Options)
        {
            if (DisabledSelector?.Invoke(item) == true) continue;
            var value = ValueSelector is null ? item : ValueSelector(item);
            if (value is null || !visible.Add(value)) continue;
            if (selected.Contains(value)) continue;
            if (selected.Count >= SelectionLimit)
                return next.Count == originalCount ? Task.CompletedTask : SetValueAsync(next);
            selected.Add(value);
            next.Add(value);
        }

        if (visible.Count == 0) return Task.CompletedTask;
        if (next.Count == originalCount) next.RemoveAll(visible.Contains);
        return SetValueAsync(next);
    }

    private async Task OnItemClickAsync(TValue? v, bool itemDisabled, int idx)
    {
        if (ReadOnly || itemDisabled || v is null) return;
        _focusedIndex = idx;
        await ToggleAsync(v);
    }

    private Task ToggleAsync(TValue v)
    {
        // A fresh list every toggle: SetValueAsync compares with the default equality
        // comparer, which is reference equality for a collection, so mutating in place
        // would be seen as "unchanged" and never notify.
        var list = Value?.ToList() ?? new List<TValue>();
        if (list.Any(x => Comparer.Equals(x, v)))
            list.RemoveAll(x => Comparer.Equals(x, v));
        else if (MaxSelectedItems is not null && list.Distinct(Comparer).Count() >= SelectionLimit)
            return Task.CompletedTask;
        else
            list.Add(v);
        return SetValueAsync(list);
    }

    private async Task OnKey(KeyboardEventArgs e)
    {
        if (Disabled || Items is null || e.AltKey || e.IsComposing) return;
        if (e.CtrlKey || e.MetaKey)
        {
            if (!ReadOnly && !e.Repeat && !e.ShiftKey && e.Key is "a" or "A")
                await ToggleVisibleAsync();
            return;
        }

        var arr = Options;
        if (arr.Count == 0) return;
        var count = Window?.Total ?? arr.Count;

        switch (e.Key)
        {
            case "ArrowDown":
                _focusedIndex = Math.Min(count - 1, _focusedIndex + 1);
                break;
            case "ArrowUp":
                _focusedIndex = Math.Clamp(_focusedIndex - 1, 0, count - 1);
                break;
            case "Home":
                _focusedIndex = 0;
                break;
            case "End":
                _focusedIndex = count - 1;
                break;
            case "Enter":
            case " ":
                var local = _focusedIndex - (Window?.Start ?? 0);
                if (!ReadOnly && (uint)local < (uint)arr.Count)
                {
                    var item = arr[local];
                    var v = ValueSelector is not null ? ValueSelector(item) : item;
                    var itemDisabled = DisabledSelector is not null && DisabledSelector(item);
                    if (!itemDisabled && v is not null) await ToggleAsync(v);
                }
                break;
            default:
                return;
        }
        StateHasChanged();
    }

    private bool HasValidationTemplate =>
        GroupHeaderTemplate is not null ||
        ItemTemplate is not null ||
        LabelTemplate is not null;
}
