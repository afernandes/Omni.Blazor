using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public class OmniVirtualKeyboardScopeTests : TestContextBase
{
    [Fact]
    public void Render_ContainingTwoFields_UsesOneSharedPanel()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<OmniVirtualKeyboardScope>(p => p
            .Add(c => c.Class, "host")
            .Add(c => c.Style, "width:100%")
            .AddUnmatched("data-id", "scope")
            .Add(c => c.AriaLabel, "Terminal")
            .AddChildContent("<input><textarea></textarea>"));

        var host = cut.Find(".omni-vkb-scope.host[data-id=scope]");
        Assert.Equal("width:100%", host.GetAttribute("style"));
        Assert.Single(cut.FindAll(".omni-vkb-panel [data-vk-pad=text] [role=group][aria-label=Terminal]"));
        Assert.NotEmpty(cut.FindAll("[data-vk-action=Character]"));
        Assert.Equal(2, cut.FindAll("input, textarea").Count);
    }

    [Fact]
    public void Render_CustomLayout_DoesNotCreateAlternateNumericPads()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<OmniVirtualKeyboardScope>(p => p
            .Add(c => c.Placement, VirtualKeyboardPlacement.Bottom)
            .Add(c => c.Layout, VirtualKeyboardLayouts.Azerty())
            .AddChildContent("<input inputmode=decimal>"));

        Assert.Single(cut.FindAll("[data-vk-pad]"));
        Assert.Single(cut.FindAll("[data-placement=Bottom] [data-vk-action=Close]"));
        Assert.Equal("a", cut.FindAll(".omni-vkb-row")[1].QuerySelector("button")!.TextContent);
    }

    [Fact]
    public void SuppressNativeKeyboard_Toggled_OnlyRequestsSuppressionWhenEnabled()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<OmniVirtualKeyboardScope>();
        Assert.Empty(cut.FindAll("[data-vk-suppress]"));
        cut.Render(p => p.Add(c => c.SuppressNativeKeyboard, true));
        Assert.Single(cut.FindAll("[data-vk-suppress=true]"));
        cut.Render(p => p.Add(c => c.SuppressNativeKeyboard, false));
        Assert.Empty(cut.FindAll("[data-vk-suppress]"));
    }

    [Fact]
    public void EditingControls_OptIn_LeavesExistingScopeCompactByDefault()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var cut = Render<OmniVirtualKeyboardScope>();
        Assert.Empty(cut.FindAll("[data-vk-repeat], .omni-vkb-editing"));
        cut.Render(p => p.Add(c => c.ShowEditingKeys, true).Add(c => c.RepeatOnHold, true));
        Assert.Equal("Fixar maiúsculas", cut.Find("[data-vk-action=Caps]").GetAttribute("aria-label"));
        Assert.EndsWith(" (Shift + Tab)", cut.Find("[data-vk-action=Previous]").GetAttribute("aria-label"));
        Assert.EndsWith(" (Tab)", cut.Find("[data-vk-action=Next]").GetAttribute("aria-label"));
        Assert.Single(cut.FindAll("[data-vk-repeat=true] .omni-vkb-editing [data-vk-action=Caps]"));
        Assert.Equal(5, cut.FindAll(".omni-vkb-editing button").Count);
    }
}
