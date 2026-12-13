using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniRadio<TValue>
{
    [CascadingParameter] internal OmniRadioGroup<TValue>? Group { get; set; }

    /// <summary>Value this radio represents; the group is selected when it equals the group's bound value. Required.</summary>
    [Parameter, EditorRequired] public TValue Value { get; set; } = default!;
    /// <summary>Text label shown next to the radio when no <c>ChildContent</c> is provided.</summary>
    [Parameter] public string? Label { get; set; }
    /// <summary>Disables this radio (also disabled when the group is disabled). Default false.</summary>
    [Parameter] public bool Disabled { get; set; }

    private bool IsDisabled => Disabled || Group?.Disabled == true || (Group?.ReadOnly == true && !IsSelected);
    private bool IsSelected => Group?.IsSelected(Value) == true;

    private string RootCss => CssBuilder.Default("omni-radio")
        .AddClass("omni-radio-selected", IsSelected)
        .AddClass("omni-radio-disabled", IsDisabled)
        .AddClass(Class)
        .Build();

    private Task OnChange(ChangeEventArgs _) =>
        !IsDisabled && Group is not null ? Group.SelectAsync(Value) : Task.CompletedTask;
}
