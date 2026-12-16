using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniSegmentedControl<TValue>
{
    public record Item(TValue Value, string Label);

    /// <summary>Currently selected value; the matching segment renders as active. Two-way bindable via @bind-Value.</summary>
    [Parameter] public TValue? Value { get; set; }
    /// <summary>Raised when a segment is selected, carrying the newly selected value.</summary>
    [Parameter] public EventCallback<TValue> ValueChanged { get; set; }
    /// <summary>The selectable segments; each Item pairs a Value with its display Label.</summary>
    [Parameter] public IEnumerable<Item>? Items { get; set; }

    /// <summary>Custom segment content, such as an icon and count. Item.Label remains the accessible name. Avoid nested interactive elements.</summary>
    [Parameter] public RenderFragment<Item>? ItemTemplate { get; set; }

    private readonly string _groupId = $"omni-segment-{Guid.NewGuid():N}";
    private string SegmentId(int index) => $"{_groupId}-{index}";

    private async Task NavigateAsync(KeyboardEventArgs args, IReadOnlyList<Item> items, int index)
    {
        if (args.AltKey || args.CtrlKey || args.MetaKey || items.Count == 0)
            return;

        var next = args.Key switch
        {
            "ArrowLeft" or "ArrowUp" => (index + items.Count - 1) % items.Count,
            "ArrowRight" or "ArrowDown" => (index + 1) % items.Count,
            "Home" => 0,
            "End" => items.Count - 1,
            _ => -1
        };
        if (next < 0) return;

        var value = items[next].Value;
        await Focus.FocusAsync(SegmentId(next));
        await Select(value);
    }

    private string RootCss => CssBuilder.Default("omni-segmented")
        .AddClass(Class)
        .Build();

    private static string ItemCss(bool active) => CssBuilder.Default()
        .AddClass("omni-active", active)
        .Build();

    private async Task Select(TValue v)
    {
        if (EqualityComparer<TValue>.Default.Equals(Value, v)) return;
        Value = v;
        if (ValueChanged.HasDelegate) await ValueChanged.InvokeAsync(v);
    }
}
