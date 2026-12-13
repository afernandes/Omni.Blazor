using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Layout;

/// <summary>
/// Behavioural contract for <see cref="OmniSplitter"/>: N-pane resizable
/// container. Tests rely on declarative panes registering through the cascading
/// parent reference.
/// </summary>
public class OmniSplitterTests : TestContextBase
{
    [Fact]
    public void Renders_default_horizontal_solid_variant()
    {
        var cut = Render<OmniSplitter>();

        var root = cut.Find(".omni-splitter");
        Assert.Contains("omni-splitter-horizontal", root.ClassName);
        Assert.Contains("omni-splitter-variant-solid", root.ClassName);
        Assert.Contains("width:100%", root.GetAttribute("style") ?? "");
        Assert.Contains("height:100%", root.GetAttribute("style") ?? "");
    }

    [Theory]
    [InlineData(SplitterVariant.Solid, "omni-splitter-variant-solid")]
    [InlineData(SplitterVariant.Line, "omni-splitter-variant-line")]
    [InlineData(SplitterVariant.Gap, "omni-splitter-variant-gap")]
    public void Applies_variant_class(SplitterVariant variant, string expected)
    {
        var cut = Render<OmniSplitter>(p => p.Add(c => c.Variant, variant));
        Assert.Contains(expected, cut.Find(".omni-splitter").ClassName);
    }

    [Theory]
    [InlineData(Orientation.Horizontal, "omni-splitter-horizontal")]
    [InlineData(Orientation.Vertical, "omni-splitter-vertical")]
    public void Applies_orientation_class(Orientation o, string expected)
    {
        var cut = Render<OmniSplitter>(p => p.Add(c => c.Orientation, o));
        Assert.Contains(expected, cut.Find(".omni-splitter").ClassName);
    }

    [Fact]
    public void UseAsOverlay_applies_overlay_class_and_omits_size_style()
    {
        var cut = Render<OmniSplitter>(p => p.Add(c => c.UseAsOverlay, true));

        var root = cut.Find(".omni-splitter");
        Assert.Contains("omni-splitter-overlay", root.ClassName);
        var style = root.GetAttribute("style") ?? "";
        Assert.DoesNotContain("width:", style);
        Assert.DoesNotContain("height:", style);
    }

    [Fact]
    public void Renders_panes_and_inserts_separator_bar()
    {
        var cut = Render<OmniSplitter>(p => p.AddChildContent(builder =>
        {
            builder.OpenComponent<OmniSplitterPane>(0);
            builder.AddAttribute(1, "Size", "50%");
            builder.AddAttribute(2, "ChildContent", (RenderFragment)(b =>
            {
                b.OpenElement(0, "div");
                b.AddAttribute(1, "data-testid", "left");
                b.AddContent(2, "L");
                b.CloseElement();
            }));
            builder.CloseComponent();
            builder.OpenComponent<OmniSplitterPane>(3);
            builder.AddAttribute(4, "Size", "50%");
            builder.AddAttribute(5, "ChildContent", (RenderFragment)(b =>
            {
                b.OpenElement(0, "div");
                b.AddAttribute(1, "data-testid", "right");
                b.AddContent(2, "R");
                b.CloseElement();
            }));
            builder.CloseComponent();
        }));

        // Both pane child contents render.
        Assert.NotNull(cut.Find("[data-testid='left']"));
        Assert.NotNull(cut.Find("[data-testid='right']"));
        // Between two panes there must be exactly one separator bar.
        Assert.Single(cut.FindAll("[role='separator']"));
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniSplitter>(p => p.Add(c => c.Class, "custom-cls"));
        Assert.Contains("custom-cls", cut.Find(".omni-splitter").ClassName);
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniSplitter>(p => p
            .AddUnmatched("data-testid", "sp"));

        Assert.Equal("sp", cut.Find(".omni-splitter").GetAttribute("data-testid"));
    }

    [Fact]
    public void Render_ScrollablePanes_OnlyExpandedGroupsReceiveKeyboardFocus()
    {
        var cut = Render<OmniSplitter>(p => p
            .AddChildContent<OmniSplitterPane>(a => a.Add(c => c.Collapsible, true)
                .AddUnmatched("aria-label", "Resumo"))
            .AddChildContent<OmniSplitterPane>());

        const string groups = ".omni-splitter-pane[role=group][tabindex='0']";
        Assert.Equal(2, cut.FindAll(groups).Count);
        Assert.Equal("Resumo", cut.Find(groups).GetAttribute("aria-label"));
        cut.Find(".omni-splitter-collapse-prev").Click();
        Assert.Single(cut.FindAll(groups));
        Assert.False(cut.Find(".omni-splitter-pane-collapsed").HasAttribute("tabindex"));
        cut.Find(".omni-splitter-expand-prev").Click();
        Assert.Equal(2, cut.FindAll(groups).Count);
    }

    [Theory]
    [InlineData(Orientation.Horizontal, "vertical")]
    [InlineData(Orientation.Vertical, "horizontal")]
    public void Resize_ConstrainedPanes_ExposesPositionAndSeparateActions(Orientation orientation, string axis)
    {
        JSInterop.Setup<double>("omniBlazor.splitterMeasure", _ => true).SetResult(1000);
        var cut = Render<OmniSplitter>(p => p.Add(c => c.Orientation, orientation)
            .AddChildContent<OmniSplitterPane>(a => a.Add(c => c.Size, "40%")
                .Add(c => c.Min, "10%").Add(c => c.Collapsible, true))
            .AddChildContent<OmniSplitterPane>(a => a.Add(c => c.Min, "20%")));
        var bar = cut.Find("[role=separator]");
        Assert.Equal(axis, bar.GetAttribute("aria-orientation"));
        Assert.Equal("40", bar.GetAttribute("aria-valuenow"));
        Assert.Equal("10", bar.GetAttribute("aria-valuemin"));
        Assert.Equal("80", bar.GetAttribute("aria-valuemax"));
        Assert.False(string.IsNullOrEmpty(bar.GetAttribute("aria-label")));
        Assert.NotNull(cut.Find("#" + bar.GetAttribute("aria-controls")));
        Assert.Empty(bar.QuerySelectorAll("button"));
        bar.KeyDown("End");
        Assert.Equal("80", bar.GetAttribute("aria-valuenow"));
        bar.KeyDown("Home");
        Assert.Equal("10", bar.GetAttribute("aria-valuenow"));
        cut.Find(".omni-splitter-collapse-prev").Click();
        Assert.Empty(cut.FindAll("[role=separator][tabindex='0']"));
        cut.Find(".omni-splitter-expand-prev").Click();
        Assert.Single(cut.FindAll("[role=separator][tabindex='0']"));
    }
}
