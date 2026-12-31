using Microsoft.Extensions.DependencyInjection;

namespace Omni.Blazor.Tests.Components.Overlay;

/// <summary>
/// Behavioural contract for <see cref="OmniTooltipHost"/>: renders nothing when
/// the service is closed, emits an <c>.omni-tooltip</c> div at the configured
/// coordinates when opened.
/// </summary>
public class OmniTooltipHostTests : TestContextBase
{
    [Fact]
    public void Renders_nothing_when_closed()
    {
        var cut = Render<OmniTooltipHost>();

        Assert.Empty(cut.FindAll(".omni-tooltip"));
    }

    [Fact]
    public async Task Renders_tooltip_when_service_opens()
    {
        var tip = Services.GetRequiredService<TooltipService>();
        var cut = Render<OmniTooltipHost>();

        tip.Open(50.5, 60, "Hello");
        await cut.InvokeAsync(() => { });

        var div = cut.Find(".omni-tooltip");
        Assert.Contains("Hello", div.TextContent);
        Assert.Equal("tooltip", div.GetAttribute("role"));
        Assert.Contains("--omni-tip-x:50.5px", div.GetAttribute("style") ?? "");
    }

    [Fact]
    public async Task OnAnchorLost_StaleRevision_PreservesNewOwner()
    {
        var service = Services.GetRequiredService<TooltipService>();
        var cut = Render<OmniTooltipHost>();
        await cut.InvokeAsync(() => service.OpenAnchored(default, "Old"));
        var revision = service.Revision;
        await cut.InvokeAsync(() => service.OpenAnchored(default, "New"));
        await cut.InvokeAsync(() => cut.Instance.OnAnchorLost(revision));
        Assert.Equal("New", service.Text);
        await cut.InvokeAsync(() => cut.Instance.OnAnchorLost(service.Revision));
        Assert.False(service.IsOpen);
        Assert.Null(service.Anchor);
    }
}
