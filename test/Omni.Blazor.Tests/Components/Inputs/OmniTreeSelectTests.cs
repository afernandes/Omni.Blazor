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

    [Fact]
    public void Check_UnloadedBranchSL34_UsesCompleteKeysBeforeExpansion()
    {
        var calls = 0;
        var cut = Render<OmniTreeSelect<int>>(p => p
            .Add(c => c.Data, new[] { 1 })
            .Add(c => c.HasChildren, n => n == 1)
            .Add(c => c.DescendantKeys, n => n == 1 ? [2, 3] : [])
            .Add(c => c.ChildrenProvider, (_, _) =>
            {
                calls++;
                return ValueTask.FromResult<IReadOnlyList<int>>([2, 3]);
            }));
        cut.Find(".omni-tree-check").Click();
        Assert.Equal([1, 2, 3], cut.Instance.Value!.Order());
        Assert.Equal(0, calls);
        cut.Find(".omni-tree-toggle").Click();
        Assert.Equal(3, cut.FindAll("[aria-checked=true]").Count);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Expand_SupersededSourceSL34_IgnoresLateChildren()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken cancellation = default;
        var cut = Render<OmniTreeSelect<int>>(p => p
            .Add(c => c.Data, new[] { 1 })
            .Add(c => c.HasChildren, n => n == 1)
            .Add(c => c.ChildrenProvider, (_, token) =>
            {
                cancellation = token;
                return new(pending.Task);
            }));
        var opening = cut.Find(".omni-tree-toggle").ClickAsync(new());
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[role=status]")));
        cut.Render(p => p.Add(c => c.ProviderVersion, 1L));
        pending.SetResult([2]);
        await opening;
        Assert.True(cancellation.IsCancellationRequested);
        Assert.Single(cut.FindAll("[role=treeitem]"));
    }

    [Fact]
    public void Search_PathSL34_ExpandsAncestorsAndRestoresLeaf()
    {
        var cut = Render<OmniTreeSelect<int>>(p => p
            .Add(c => c.Data, new[] { 1 })
            .Add(c => c.SearchPaths, new IReadOnlyList<int>[] { new[] { 1, 2, 3 } })
            .Add(c => c.HasChildren, n => n < 3)
            .Add(c => c.LeafOnly, true)
            .Add(c => c.Value, new[] { 3 })
            .Add(c => c.ChildrenProvider, (_, _) => throw new InvalidOperationException()));
        Assert.Equal(3, cut.FindAll("[role=treeitem]").Count);
        Assert.Equal(2, cut.FindAll(".omni-tree-check[disabled]").Count);
        Assert.Single(cut.FindAll("[aria-checked=true]"));
    }

    [Fact]
    public void Expand_FailedBranchSL36_RetriesAndRejectsCycle()
    {
        var calls = 0;
        var cut = Render<OmniTreeSelect<int>>(p => p
            .Add(c => c.Data, new[] { 1 })
            .Add(c => c.HasChildren, key => key == 1)
            .Add(c => c.ChildrenProvider, (_, _) =>
                ValueTask.FromResult<IReadOnlyList<int>>(++calls == 1 ? [1] : [2])));
        cut.Find(".omni-tree-toggle").Click();
        Assert.Single(cut.FindAll("[role=alert]"));
        cut.Find(".omni-tree-toggle").Click();
        cut.Find(".omni-tree-toggle").Click();
        Assert.Empty(cut.FindAll("[role=alert]"));
        Assert.Equal(2, cut.FindAll("[role=treeitem]").Count);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Render_DropdownSL36_UsesThemedInputSurface()
    {
        var cut = Render<OmniTreeSelect<int>>(p => p.Add(c => c.Dropdown, true));
        Assert.Single(cut.FindAll("button.omni-input.omni-select-trigger[aria-haspopup=tree]"));
    }
}
