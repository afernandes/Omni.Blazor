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
}
