using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniVirtualKeyboardScope : IAsyncDisposable
{
    [Inject] private IOmniInputsJsModule Inputs { get; set; } = default!;

    /// <summary>Default keyboard for text fields.</summary>
    [Parameter] public VirtualKeyboardType Type { get; set; }

    /// <summary>Custom layout for all fields, overriding the built-in keyboard.</summary>
    [Parameter] public VirtualKeyboardLayout? Layout { get; set; }

    /// <summary>Accessible keyboard name. Defaults to the localized name.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    /// <summary>Choose a numeric or decimal pad from the focused input mode when no custom layout is supplied.</summary>
    [Parameter] public bool AutoLayout { get; set; } = true;

    /// <summary>Inline is always visible. Other placements open when an editable field receives focus.</summary>
    [Parameter] public VirtualKeyboardPlacement Placement { get; set; }

    /// <summary>Request inputmode="none" on eligible fields while mounted. The browser decides whether to hide its keyboard.</summary>
    [Parameter] public bool SuppressNativeKeyboard { get; set; }

    /// <summary>Allow holding a character, space, Backspace or cursor key to repeat it. Off by default.</summary>
    [Parameter] public bool RepeatOnHold { get; set; }

    /// <summary>Show Caps Lock, cursor movement and previous/next field keys.</summary>
    [Parameter] public bool ShowEditingKeys { get; set; }

    private readonly ElementRegistration _registration = new();
    private string RootCss => CssBuilder.Default("omni-vkb-scope").AddClass(Class).Build();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
            await _registration.AttachAsync(Inputs, "mountVirtualKeyboard", Element);
    }

    public ValueTask DisposeAsync() => _registration.DisposeAsync();
}
