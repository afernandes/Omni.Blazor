using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public class OmniTreeSelectTests : TestContextBase
{
    private static readonly RenderFragment Nodes = builder =>
    {
        builder.OpenComponent<OmniTreeItem>(0);
        builder.AddAttribute(1, nameof(OmniTreeItem.Value), 1);
        builder.AddAttribute(2, nameof(OmniTreeItem.Text), "Sul");
        builder.AddAttribute(3, nameof(OmniTreeItem.Expanded), true);
        builder.AddAttribute(4, nameof(OmniTreeItem.ChildContent), (RenderFragment)(child =>
        {
            child.OpenComponent<OmniTreeItem>(0);
            child.AddAttribute(1, nameof(OmniTreeItem.Value), 2);
            child.AddAttribute(2, nameof(OmniTreeItem.Text), "PR");
            child.CloseComponent();
        }));
        builder.CloseComponent();
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Check_ParentSL29_RespectsPropagationAndFieldBinding(bool cascade)
    {
        IEnumerable<int>? selected = null;
        var cut = Render<OmniTreeSelect<int>>(p => p
            .Add(c => c.Class, "custom")
            .Add(c => c.Style, "width:90%")
            .AddUnmatched("aria-label", "Locais")
            .Add(c => c.ChildContent, Nodes)
            .Add(c => c.AllowCheckChildren, cascade)
            .Add(c => c.ValueChanged, (IEnumerable<int>? value) => selected = value));
        var root = cut.Find(".omni-tree-select.custom[role=tree]");
        Assert.Equal("Locais", root.GetAttribute("aria-label"));
        Assert.Contains("width:90%", root.GetAttribute("style"));
        cut.Find(".omni-tree-check").Click();
        Assert.Equal(cascade ? new[] { 1, 2 } : [1], selected!.Order());
        cut.Render(p => p.Add(c => c.Value, new[] { 2 }).Add(c => c.ReadOnly, true));
        Assert.True(cut.Find("[role=tree]").HasAttribute("inert"));
        cut.Find(".omni-tree-check").Click();
        Assert.Equal([2], cut.Instance.Value);
    }
}
