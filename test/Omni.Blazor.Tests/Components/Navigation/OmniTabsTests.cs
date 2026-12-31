using Bunit;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Navigation;

public class OmniTabsTests : TestContextBase
{
    [Fact]
    public void Renders_root_with_omni_tabs_class()
    {
        var cut = Render<OmniTabs>();
        var root = cut.Find(".omni-tabs");
        Assert.NotNull(root);
        Assert.NotNull(cut.Find(".omni-tabs-bar"));
        Assert.NotNull(cut.Find(".omni-tabs-body"));
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniTabs>(p => p.Add(c => c.Class, "my-tabs"));
        Assert.Contains("my-tabs", cut.Find(".omni-tabs").ClassName);
    }

    [Fact]
    public void Forwards_consumer_Style_to_root()
    {
        var cut = Render<OmniTabs>(p => p.Add(c => c.Style, "background: red"));
        Assert.Equal("background: red", cut.Find(".omni-tabs").GetAttribute("style"));
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniTabs>(p => p
            .AddUnmatched("data-testid", "tabs"));
        Assert.Equal("tabs", cut.Find(".omni-tabs").GetAttribute("data-testid"));
    }

    [Fact]
    public void Renders_tab_buttons_for_each_registered_item()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        var buttons = cut.FindAll(".omni-tab");
        Assert.Equal(2, buttons.Count);
        Assert.Contains("One", buttons[0].TextContent);
        Assert.Contains("Two", buttons[1].TextContent);
    }

    [Fact]
    public void First_registered_tab_is_active_by_default()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        Assert.Contains("omni-active", cut.FindAll(".omni-tab")[0].ClassName);
    }

    [Fact]
    public void Click_activates_target_tab()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        cut.FindAll(".omni-tab")[1].Click();

        Assert.DoesNotContain("omni-active", cut.FindAll(".omni-tab")[0].ClassName);
        Assert.Contains("omni-active", cut.FindAll(".omni-tab")[1].ClassName);
    }

    [Fact]
    public void Tab_bar_has_tablist_role()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One")));

        Assert.Equal("tablist", cut.Find(".omni-tabs-bar").GetAttribute("role"));
    }

    [Fact]
    public void Each_tab_button_has_tab_role()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        var buttons = cut.FindAll(".omni-tab");
        Assert.All(buttons, b => Assert.Equal("tab", b.GetAttribute("role")));
    }

    [Fact]
    public void Active_body_has_tabpanel_role()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One")));

        Assert.Equal("tabpanel", cut.Find(".omni-tabs-body").GetAttribute("role"));
    }

    [Fact]
    public void Aria_selected_is_true_only_on_active_tab()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        var buttons = cut.FindAll(".omni-tab");
        Assert.Equal("true", buttons[0].GetAttribute("aria-selected"));
        Assert.Equal("false", buttons[1].GetAttribute("aria-selected"));
    }

    [Fact]
    public void Aria_selected_follows_active_tab_after_click()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        cut.FindAll(".omni-tab")[1].Click();

        var buttons = cut.FindAll(".omni-tab");
        Assert.Equal("false", buttons[0].GetAttribute("aria-selected"));
        Assert.Equal("true", buttons[1].GetAttribute("aria-selected"));
    }

    [Fact]
    public void Active_panel_is_labelled_by_active_tab()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        var activeTab = cut.FindAll(".omni-tab")[0];
        var panel = cut.Find(".omni-tabs-body");

        var tabId = activeTab.GetAttribute("id");
        Assert.False(string.IsNullOrEmpty(tabId));
        Assert.Equal(tabId, panel.GetAttribute("aria-labelledby"));
        Assert.Equal(activeTab.GetAttribute("aria-controls"), panel.GetAttribute("id"));
    }

    [Fact]
    public void ActiveIndex_selects_the_matching_tab_instead_of_the_first()
    {
        var cut = Render<OmniTabs>(p => p
            .Add(c => c.ActiveIndex, 1)
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        var buttons = cut.FindAll(".omni-tab");
        Assert.DoesNotContain("omni-active", buttons[0].ClassName);
        Assert.Contains("omni-active", buttons[1].ClassName);
    }

    [Fact]
    public void Click_fires_ActiveIndexChanged_with_the_clicked_tabs_index()
    {
        var captured = -1;
        var cut = Render<OmniTabs>(p => p
            .Add(c => c.ActiveIndexChanged, EventCallback.Factory.Create<int>(this, v => captured = v))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        cut.FindAll(".omni-tab")[1].Click();

        Assert.Equal(1, captured);
    }

    [Fact]
    public void Omitting_ActiveIndex_keeps_the_first_tab_active_by_default()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));

        Assert.Contains("omni-active", cut.FindAll(".omni-tab")[0].ClassName);
    }

    [Fact]
    public void Render_MultipleTabs_ResolvesEachPanelWithoutMountingInactiveContent()
    {
        var events = new List<int>();
        var cut = Render<OmniTabs>(p => p
            .Add(c => c.ActiveIndexChanged, events.Add)
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One").AddChildContent("First body"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two").AddChildContent("Second body")));

        var tabs = cut.FindAll("[role=tab]");
        Assert.Equal(["0", "-1"], tabs.Select(tab => tab.GetAttribute("tabindex")));
        foreach (var tab in tabs)
        {
            var panel = cut.Find("#" + tab.GetAttribute("aria-controls"));
            Assert.Equal(tab.Id, panel.GetAttribute("aria-labelledby"));
            Assert.Equal(tab.GetAttribute("aria-selected") == "false", panel.HasAttribute("hidden"));
        }
        Assert.DoesNotContain("Second body", cut.Markup);
        tabs[1].Click();
        cut.FindAll("[role=tab]")[1].Click();
        Assert.Equal([1], events);
        Assert.DoesNotContain("First body", cut.Markup);
        Assert.Contains("Second body", cut.Markup);
    }

    [Fact]
    public void Render_ParentRenamesActiveTab_UpdatesNameAndPreservesSelection()
    {
        static RenderFragment Tabs(string title, string? icon = null) => builder =>
        {
            builder.OpenComponent<OmniTabItem>(0);
            builder.AddAttribute(1, nameof(OmniTabItem.Title), "One");
            builder.CloseComponent();
            builder.OpenComponent<OmniTabItem>(2);
            builder.AddAttribute(3, nameof(OmniTabItem.Title), title);
            builder.AddAttribute(4, nameof(OmniTabItem.Icon), icon);
            builder.CloseComponent();
        };

        var cut = Render<OmniTabs>(p => p.AddChildContent(Tabs("Two")));
        cut.FindAll("[role=tab]")[1].Click();
        cut.Render(p => p.AddChildContent(Tabs("Updated")));
        Assert.Equal("Updated", cut.Find("[role=tab][aria-selected=true]").TextContent.Trim());
        Assert.Empty(cut.FindComponents<OmniIcon>());

        cut.Render(p => p.AddChildContent(Tabs("Updated", "home")));
        Assert.Equal("home", Assert.Single(cut.FindComponents<OmniIcon>()).Instance.Name);
        Assert.Equal("Updated", cut.Find("[role=tab][aria-selected=true] span:last-child").TextContent.Trim());
        Assert.Single(cut.FindAll("[role=tab][tabindex='0']"));
    }

    [Fact]
    public void Render_SelectedTabRemoved_RestoresSingleTabStop()
    {
        var cut = Render<OmniTabs>(p => p
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Two")));
        cut.FindAll("[role=tab]")[1].Click();
        cut.Render(p => p.AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "One")));
        Assert.Single(cut.FindAll("[role=tab][tabindex='0'][aria-selected=true]"));
        Assert.Single(cut.FindAll("[role=tabpanel]"));
    }

    [Fact]
    public void Remove_ActiveMiddleTabNV03_SelectsNextSibling()
    {
        static Microsoft.AspNetCore.Components.RenderFragment Tabs(params string[] titles) => builder =>
        {
            foreach (var title in titles)
            {
                builder.OpenComponent<OmniTabItem>(0);
                builder.SetKey(title);
                builder.AddAttribute(1, nameof(OmniTabItem.Title), title);
                builder.CloseComponent();
            }
        };
        var cut = Render<OmniTabs>(p => p.AddChildContent(Tabs("A", "B", "C")));
        cut.FindAll("[role=tab]")[1].Click();
        cut.Render(p => p.AddChildContent(Tabs("A", "C")));
        Assert.Equal("C", cut.Find("[aria-selected=true]").TextContent.Trim());
    }

    [Fact]
    public void Render_KeepAliveNV03_PreservesPanelIdentityAndReleasesOnOptOut()
    {
        var cut = Render<OmniTabs>(p => p.Add(c => c.KeepAlive, true)
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "A")
                .AddChildContent<OmniButton>(b => b.Add(c => c.Text, "Save")))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "B")));
        var button = cut.FindComponent<OmniButton>().Instance;
        cut.FindAll("[role=tab]")[1].Click();
        Assert.Same(button, cut.FindComponent<OmniButton>().Instance);
        Assert.Single(cut.FindAll("[role=tabpanel][hidden] button"));
        cut.Render(p => p.Add(c => c.KeepAlive, false));
        Assert.Empty(cut.FindComponents<OmniButton>());
    }

    [Fact]
    public async Task CloseAsync_PendingGuard_RejectsDuplicatesAndSupportsVeto()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var closed = 0;
        var cut = Render<OmniTabs>(p => p
            .Add(c => c.CanCloseAsync, (_, _) => { calls++; return gate.Task; })
            .Add(c => c.OnClosed, _ => closed++)
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "A").Add(c => c.Closable, true)));
        var pending = cut.InvokeAsync(() => cut.Instance.CloseAsync(0));
        await cut.InvokeAsync(() => cut.Instance.CloseAsync(0));
        gate.SetResult(false);
        await pending;
        Assert.Equal(1, calls);
        Assert.Single(cut.FindAll("[role=tab]"));
        gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        gate.SetResult(true);
        cut.Find(".omni-tab-close").Click();
        Assert.Equal(1, closed);
        Assert.Empty(cut.FindAll("[role=tabpanel]"));
    }

    [Fact]
    public async Task MoveTabAsync_PinnedBoundary_PreservesActiveIdentity()
    {
        var cut = Render<OmniTabs>(p => p.Add(c => c.Reorderable, true)
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "A").AddUnmatched("id", "a"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "B").AddUnmatched("id", "b"))
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "C").AddUnmatched("id", "c").Add(c => c.Pinned, true).Add(c => c.Closable, true)));
        await cut.InvokeAsync(() => cut.Instance.MoveTabAsync("a-tab", "c-tab"));
        await cut.InvokeAsync(() => cut.Instance.CloseAsync(0));
        Assert.Equal("cab", string.Concat(cut.FindAll("[role=tab]").Select(x => x.Id![0])));
        await cut.InvokeAsync(() => cut.Instance.MoveTabAsync("a-tab", "b-tab"));
        Assert.Equal("cba", string.Concat(cut.FindAll("[role=tab]").Select(x => x.Id![0])));
        Assert.Equal("a-tab", cut.Find("[aria-selected=true]").Id);
    }

    [Fact]
    public async Task CloseAsync_DisposedDuringGuard_CancelsAndIgnoresLateApproval()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken token = default;
        var closed = false;
        var cut = Render<OmniTabs>(p => p.Add(c => c.CanCloseAsync, (_, ct) =>
            {
                token = ct;
                return gate.Task;
            })
            .Add(c => c.OnClosed, _ => closed = true)
            .AddChildContent<OmniTabItem>(t => t.Add(c => c.Title, "Draft").Add(c => c.Closable, true)));
        var pending = cut.InvokeAsync(() => cut.Instance.CloseAsync(0));
        cut.WaitForAssertion(() => Assert.True(token.CanBeCanceled));
        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
        gate.SetResult(true);
        await pending;
        Assert.True(token.IsCancellationRequested);
        Assert.False(closed);
    }

    [Fact]
    public void ShowTabList_SelectHiddenTab_UpdatesSelectionAndClosesList()
    {
        var cut = Render<OmniTabs>(p => p.Add(c => c.ShowTabList, true)
            .AddChildContent<OmniTabItem>(x => x.Add(t => t.Title, "One"))
            .AddChildContent<OmniTabItem>(x => x.Add(t => t.Title, "Two")));
        cut.Find(".omni-tab-list button").Click();
        Assert.Equal("One", cut.Find("[aria-current=true]").TextContent.Trim());
        cut.FindAll("[role=menuitem]")[1].Click();
        Assert.Empty(cut.FindAll("[role=menu]"));
        Assert.Equal("Two", cut.Find("[aria-selected=true]").TextContent.Trim());
    }

    [Fact]
    public async Task CloseOthersAsync_Veto_StopsBeforeLaterTabsAndKeepsPinnedAndSelected()
    {
        var cut = Render<OmniTabs>(p => p
            .Add(c => c.CanCloseAsync, (item, _) => Task.FromResult(item.Title != "Draft"))
            .AddChildContent<OmniTabItem>(x => x.Add(t => t.Title, "Fixed").Add(t => t.Pinned, true).Add(t => t.Closable, true))
            .AddChildContent<OmniTabItem>(x => x.Add(t => t.Title, "A").Add(t => t.Closable, true))
            .AddChildContent<OmniTabItem>(x => x.Add(t => t.Title, "B").Add(t => t.Closable, true))
            .AddChildContent<OmniTabItem>(x => x.Add(t => t.Title, "Draft").Add(t => t.Closable, true))
            .AddChildContent<OmniTabItem>(x => x.Add(t => t.Title, "Later").Add(t => t.Closable, true)));
        cut.FindAll("[role=tab]")[2].Click();
        await cut.InvokeAsync(cut.Instance.CloseFollowingAsync);
        Assert.Equal(5, cut.FindAll("[role=tab]").Count);
        await cut.InvokeAsync(cut.Instance.CloseOthersAsync);
        Assert.Equal(["Fixed", "B", "Draft", "Later"], cut.FindAll("[role=tab]").Select(x => x.TextContent.Trim()));
        Assert.Contains("B", cut.Find("[aria-selected=true]").TextContent);
    }

    [Fact]
    public async Task CloseFollowingAsync_ReorderedTabs_UsesDisplayOrder()
    {
        var cut = Render<OmniTabs>(p => p.Add(c => c.Reorderable, true)
            .AddChildContent<OmniTabItem>(x => x.AddUnmatched("id", "a").Add(t => t.Title, "A").Add(t => t.Closable, true))
            .AddChildContent<OmniTabItem>(x => x.AddUnmatched("id", "b").Add(t => t.Title, "B").Add(t => t.Closable, true))
            .AddChildContent<OmniTabItem>(x => x.AddUnmatched("id", "c").Add(t => t.Title, "C").Add(t => t.Closable, true)));
        await cut.InvokeAsync(() => cut.Instance.MoveTabAsync("b-tab", "a-tab"));
        await cut.InvokeAsync(cut.Instance.CloseFollowingAsync);
        Assert.Equal(["b-tab", "a-tab"], cut.FindAll("[role=tab]").Select(x => x.Id));
        Assert.Equal("a-tab", cut.Find("[aria-selected=true]").Id);
    }

    [Fact]
    public void ShowTabList_ToggleFeature_DoesNotReopenDismissedList()
    {
        var cut = Render<OmniTabs>(p => p.Add(c => c.ShowTabList, true)
            .AddChildContent<OmniTabItem>(x => x.Add(t => t.Title, "Only")));
        cut.Find(".omni-tab-list button").Click();
        Assert.Single(cut.FindAll("[role=menu]"));
        cut.Render(p => p.Add(c => c.ShowTabList, false));
        cut.Render(p => p.Add(c => c.ShowTabList, true));
        Assert.Empty(cut.FindAll("[role=menu]"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CloseGroupAsync_SelectionChangesDuringApproval_KeepsNewSelection(bool following)
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken token = default;
        var closed = new List<string>();
        var cut = Render<OmniTabs>(p => p.Add(c => c.CanCloseAsync, (_, ct) =>
            {
                token = ct;
                return gate.Task;
            })
            .Add(c => c.OnClosed, item => closed.Add(item.Title))
            .AddChildContent<OmniTabItem>(x => x.Add(c => c.Title, "One"))
            .AddChildContent<OmniTabItem>(x => x.Add(c => c.Title, "Two").Add(c => c.Closable, true))
            .AddChildContent<OmniTabItem>(x => x.Add(c => c.Title, "Three").Add(c => c.Closable, true)));
        var pending = cut.InvokeAsync(() => following
            ? cut.Instance.CloseFollowingAsync()
            : cut.Instance.CloseOthersAsync());
        cut.WaitForAssertion(() => Assert.True(token.CanBeCanceled));
        cut.FindAll("[role=tab]")[1].Click();
        gate.SetResult(true);
        await pending;
        Assert.Empty(closed);
        Assert.True(token.IsCancellationRequested);
        Assert.Equal("Two", cut.Find("[aria-selected=true]").TextContent.Trim());
    }

    [Fact]
    public async Task CloseAsync_IndividualApprovalDuringNavigation_ClosesRequestedTabOnly()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken token = default;
        var cut = Render<OmniTabs>(p => p.Add(c => c.CanCloseAsync, (_, ct) =>
            {
                token = ct;
                return gate.Task;
            })
            .AddChildContent<OmniTabItem>(x => x.Add(c => c.Title, "One").Add(c => c.Closable, true))
            .AddChildContent<OmniTabItem>(x => x.Add(c => c.Title, "Two")));
        var pending = cut.InvokeAsync(() => cut.Instance.CloseAsync(0));
        cut.WaitForAssertion(() => Assert.True(token.CanBeCanceled));
        cut.FindAll("[role=tab]")[1].Click();
        gate.SetResult(true);
        await pending;
        Assert.False(token.IsCancellationRequested);
        Assert.Equal("Two", Assert.Single(cut.FindAll("[role=tab]")).TextContent.Trim());
    }
}
