using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class OmniDashboardTests : TestContextBase
{
    [Fact]
    public void Restore_EditedLayout_KeepsTrustedCatalogAndRejectsUnknownVersions()
    {
        var original = new DashboardLayout([new("a", "Orders"), new("b", "Sales")]);
        var json = original.Move("a", 1).Resize("a", 8, 2).Toggle("b").Export();
        Assert.True(original.TryRestore(json, out var updated));
        Assert.Equal(8, updated.Widgets[1].Width);
        Assert.Equal(2, updated.Widgets[1].Height);
        Assert.False(updated.Widgets[0].Visible);
        Assert.Equal("Orders", updated.Widgets[1].Title);
        foreach (var invalid in new[] { "{}", json.Replace("8", "18"), json.Replace("\"b\"", "\"a\""),
            json.Replace("version\":1", "version\":2") })
        {
            Assert.False(original.TryRestore(invalid, out var unchanged));
            Assert.Same(original, unchanged);
        }
    }

    [Fact]
    public void Render_MoveWithButtons_EmitsReorderedLayout()
    {
        var layout = new DashboardLayout([new("a", "Orders"), new("b", "Sales")]);
        var cut = Render<OmniDashboard>(p => p.Add(c => c.Layout, layout)
            .Add(c => c.LayoutChanged, next => layout = next)
            .Add(c => c.WidgetTemplate, widget => builder => builder.AddContent(0, widget.Id))
            .Add(c => c.Class, "custom").Add(c => c.Style, "width:100%").AddUnmatched("data-test", "panel"));
        Assert.Contains("width:100%", cut.Find(".custom[data-test=panel]").GetAttribute("style"));
        cut.Find("button").Click();
        cut.FindAll(".dashboard-tile button")[1].Click();
        Assert.Equal("b", layout.Widgets[0].Id);
    }
}
