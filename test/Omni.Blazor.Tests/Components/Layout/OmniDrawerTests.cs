using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Layout;

/// <summary>
/// Behavioural contract for <see cref="OmniDrawer"/>: aside element with
/// anchor / variant / collapsed / open state.
/// </summary>
public class OmniDrawerTests : TestContextBase
{
    [Fact]
    public async Task DisposeAsync_CancelamentoDuranteLimpeza_LiberaRecursosUmaVez()
    {
        JSInterop.Setup<bool>("omniBlazor.teardownOverlay", _ => true).SetException(new TaskCanceledException());
        var cut = Render<OmniDrawer>(p => p.Add(c => c.Open, true).Add(c => c.Variant, DrawerVariant.Temporary));

        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());

        JSInterop.VerifyInvoke("omniBlazor.teardownOverlay", 1);
        JSInterop.VerifyInvoke("omniBlazor.unlockScroll", 1);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Navigate_OptionChanged_UsesCurrentAutoCloseSetting(bool initial, bool current)
    {
        var nav = Services.GetRequiredService<NavigationManager>();
        var cut = Render<OmniDrawer>(p => p
            .Add(d => d.Variant, DrawerVariant.Temporary)
            .Add(d => d.AutoCloseOnNavigate, initial)
            .Add(d => d.Open, true));
        cut.Render(p => p.Add(d => d.AutoCloseOnNavigate, current));
        await cut.InvokeAsync(() => nav.NavigateTo("/invoices"));
        Assert.Equal(!current, cut.Instance.IsOpen);
    }

    [Fact]
    public async Task Resize_ResponsiveVariantReplaced_KeepsTemporaryDrawerState()
    {
        var service = Services.GetRequiredService<BreakpointService>();
        var cut = Render<OmniDrawer>(p => p.Add(d => d.Variant, DrawerVariant.Responsive));
        await cut.InvokeAsync(() => service.OnBreakpointChanged("sm"));
        cut.Render(p => p.Add(d => d.Variant, DrawerVariant.Temporary).Add(d => d.Open, false));
        await cut.InvokeAsync(() => service.OnBreakpointChanged("lg"));
        Assert.False(cut.Instance.IsOpen);
    }

    [Fact]
    public async Task Resize_SwitchToResponsive_TracksViewport()
    {
        var service = Services.GetRequiredService<BreakpointService>();
        var cut = Render<OmniDrawer>(p => p.Add(d => d.Variant, DrawerVariant.Persistent));
        cut.Render(p => p.Add(d => d.Variant, DrawerVariant.Responsive).Add(d => d.Open, true));
        await cut.InvokeAsync(() => service.OnBreakpointChanged("sm"));
        Assert.True(cut.Instance.IsMobile);
        Assert.False(cut.Instance.IsOpen);
        Assert.True(cut.Find("aside").HasAttribute("inert"));
    }

    [Fact]
    public void Renders_default_drawer_aside_with_base_classes()
    {
        var cut = Render<OmniDrawer>(p => p.AddChildContent("body"));

        var aside = cut.Find("aside");
        Assert.Contains("omni-sidebar", aside.ClassName);
        Assert.Contains("omni-drawer", aside.ClassName);
        // Default Anchor=Left → data-anchor="left".
        Assert.Equal("left", aside.GetAttribute("data-anchor"));
        // Default Variant=Responsive → data-variant="responsive".
        Assert.Equal("responsive", aside.GetAttribute("data-variant"));
        // Default Open=true.
        Assert.Equal("1", aside.GetAttribute("data-open"));
        Assert.Contains("body", aside.TextContent);
    }

    [Theory]
    [InlineData(DrawerAnchor.Left, "left")]
    [InlineData(DrawerAnchor.Right, "right")]
    public void Applies_anchor_attribute(DrawerAnchor anchor, string expected)
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Anchor, anchor)
            .AddChildContent("X"));

        Assert.Equal(expected, cut.Find("aside").GetAttribute("data-anchor"));
    }

    [Theory]
    [InlineData(DrawerVariant.Persistent, "persistent")]
    [InlineData(DrawerVariant.Mini, "mini")]
    [InlineData(DrawerVariant.Temporary, "temporary")]
    [InlineData(DrawerVariant.Responsive, "responsive")]
    public void Applies_variant_attribute(DrawerVariant variant, string expected)
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Variant, variant)
            .AddChildContent("X"));

        Assert.Equal(expected, cut.Find("aside").GetAttribute("data-variant"));
    }

    [Fact]
    public void Mini_variant_with_Open_false_marks_collapsed_class()
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Variant, DrawerVariant.Mini)
            .Add(c => c.Open, false)
            .AddChildContent("X"));

        var aside = cut.Find("aside");
        Assert.Contains("omni-drawer-collapsed", aside.ClassName);
        Assert.Contains("omni-sidebar-collapsed", aside.ClassName);
    }

    [Fact]
    public void Explicit_Collapsed_true_overrides_variant()
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Variant, DrawerVariant.Persistent)
            .Add(c => c.Collapsed, true)
            .AddChildContent("X"));

        Assert.Contains("omni-drawer-collapsed", cut.Find("aside").ClassName);
        Assert.True(cut.Instance.IsCollapsed);
    }

    [Fact]
    public void Renders_Header_and_Footer_slots()
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Header, builder =>
            {
                builder.OpenElement(0, "div");
                builder.AddAttribute(1, "data-testid", "head");
                builder.CloseElement();
            })
            .Add(c => c.Footer, builder =>
            {
                builder.OpenElement(0, "div");
                builder.AddAttribute(1, "data-testid", "foot");
                builder.CloseElement();
            })
            .AddChildContent("body"));

        Assert.NotNull(cut.Find(".omni-drawer-header [data-testid='head']"));
        Assert.NotNull(cut.Find(".omni-drawer-footer-slot [data-testid='foot']"));
    }

    [Fact]
    public async Task OpenAsync_and_CloseAsync_toggle_state()
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Open, false)
            .Add(c => c.Variant, DrawerVariant.Temporary)
            .AddChildContent("X"));

        Assert.False(cut.Instance.Open);

        await cut.InvokeAsync(() => cut.Instance.OpenAsync());
        Assert.True(cut.Instance.Open);

        await cut.InvokeAsync(() => cut.Instance.CloseAsync());
        Assert.False(cut.Instance.Open);
    }

    [Fact]
    public async Task ToggleAsync_flips_Open()
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Open, false)
            .Add(c => c.Variant, DrawerVariant.Temporary)
            .AddChildContent("X"));

        await cut.InvokeAsync(() => cut.Instance.ToggleAsync());
        Assert.True(cut.Instance.Open);

        await cut.InvokeAsync(() => cut.Instance.ToggleAsync());
        Assert.False(cut.Instance.Open);
    }

    [Fact]
    public void Width_param_emits_css_variable()
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Width, "320px")
            .AddChildContent("X"));

        Assert.Contains("--omni-drawer-w: 320px", cut.Find("aside").GetAttribute("style") ?? "");
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Class, "custom-cls")
            .AddChildContent("X"));

        Assert.Contains("custom-cls", cut.Find("aside").ClassName);
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniDrawer>(p => p
            .AddUnmatched("data-testid", "drawer")
            .AddUnmatched("aria-label", "Sidebar")
            .AddChildContent("X"));

        var aside = cut.Find("aside");
        Assert.Equal("drawer", aside.GetAttribute("data-testid"));
        Assert.Equal("Sidebar", aside.GetAttribute("aria-label"));
    }

    [Fact]
    public void Drawer_TemporaryMode_OnlyOpenContentIsInteractive()
    {
        var cut = Render<OmniDrawer>(p => p
            .Add(c => c.Variant, DrawerVariant.Temporary)
            .Add(c => c.Open, false)
            .AddChildContent("<button>Item</button>"));
        Assert.True(cut.Find("aside").HasAttribute("inert"));
        cut.Render(p => p.Add(c => c.Open, true));
        var panel = cut.Find("aside");
        Assert.False(panel.HasAttribute("inert"));
        Assert.Equal("dialog", panel.GetAttribute("role"));
        Assert.Equal("true", panel.GetAttribute("aria-modal"));
        Assert.False(string.IsNullOrWhiteSpace(panel.GetAttribute("aria-label")));
    }

    [Fact]
    public void Persist_SwitchDrawerKeyNV01_ReadsOncePerPreference()
    {
        JSInterop.Setup<string>("omniBlazor.storageGet", "omni.drawer.first").SetResult("0");
        JSInterop.Setup<string>("omniBlazor.storageGet", "omni.drawer.second").SetResult("1");
        var cut = Render<OmniDrawer>(p => p.Add(d => d.Variant, DrawerVariant.Mini)
            .Add(d => d.Persist, true).Add(d => d.PersistKey, "first"));
        Assert.True(cut.Instance.IsCollapsed);
        cut.Render(p => p.Add(d => d.PersistKey, "second"));
        cut.Render();
        Assert.False(cut.Instance.IsCollapsed);
        JSInterop.VerifyInvoke("omniBlazor.storageGet", 2);
    }

    [Fact]
    public void Persist_InvalidValueNV01_PreservesOpenState()
    {
        JSInterop.Setup<string>("omniBlazor.storageGet", _ => true).SetResult("broken");
        var cut = Render<OmniDrawer>(p => p.Add(d => d.Variant, DrawerVariant.Mini)
            .Add(d => d.Persist, true).Add(d => d.Open, true));
        Assert.False(cut.Instance.IsCollapsed);
    }

    [Fact]
    public async Task Restore_PendingReadNV01_DoesNotOverrideUserAction()
    {
        var read = JSInterop.Setup<string>("omniBlazor.storageGet", _ => true);
        var cut = Render<OmniDrawer>(p => p.Add(d => d.Persist, true)
            .Add(d => d.Variant, DrawerVariant.Mini).Add(d => d.Open, false));
        await cut.InvokeAsync(cut.Instance.OpenAsync);
        await cut.InvokeAsync(() => read.SetResult("0"));
        Assert.False(cut.Instance.IsCollapsed);
        JSInterop.VerifyInvoke("omniBlazor.storageSet");
    }

    [Fact]
    public async Task ResizeWidthAsync_SavedWidth_ClampsAndIgnoresOverlay()
    {
        JSInterop.Setup<string>("omniBlazor.storageGet", "omni.drawer.width.orders").SetResult("800");
        var changes = new List<string>();
        var cut = Render<OmniDrawer>(p => p.Add(d => d.Resizable, true)
            .Add(d => d.WidthPersistKey, "orders").Add(d => d.WidthChanged, changes.Add)
            .Add(d => d.Variant, DrawerVariant.Persistent));
        Assert.Contains("520px", cut.Find("aside").GetAttribute("style"));
        await cut.InvokeAsync(() => cut.Instance.ResizeWidthAsync(100));
        Assert.Equal("180px", Assert.Single(changes));
        cut.Render(p => p.Add(d => d.Variant, DrawerVariant.Temporary));
        Assert.Empty(cut.FindAll("[role=separator]"));
        await cut.InvokeAsync(() => cut.Instance.ResizeWidthAsync(300));
        Assert.Single(changes);
        JSInterop.VerifyInvoke("omniBlazor.storageSet");
    }

    [Fact]
    public async Task ResizeWidthAsync_LatePreference_DoesNotOverrideUserResize()
    {
        var read = JSInterop.Setup<string>("omniBlazor.storageGet", _ => true);
        var cut = Render<OmniDrawer>(p => p.Add(d => d.Resizable, true)
            .Add(d => d.WidthPersistKey, "late").Add(d => d.Variant, DrawerVariant.Persistent));
        await cut.InvokeAsync(() => cut.Instance.ResizeWidthAsync(265));
        await cut.InvokeAsync(() => read.SetResult("300"));
        Assert.Contains("265px", cut.Find("aside").GetAttribute("style"));
    }
}
