using Bunit;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

/// <summary>
/// Behavioural contract for <see cref="OmniListBox{TValue}"/>: option
/// rendering, single selection, MaxHeight forwarding, and the
/// cross-cutting splat. Multi-selection lives in
/// <see cref="OmniMultiListBox{TValue}"/> and has its own tests.
/// </summary>
public class OmniListBoxTests : TestContextBase
{
    [Fact]
    public void Navigate_ReadOnly_ExposesActiveOptionWithoutChangingSelection()
    {
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "Recife", "Manaus" })
            .Add(c => c.ReadOnly, true));
        var list = cut.Find("[role=listbox]");
        Assert.Equal("true", list.GetAttribute("aria-readonly"));
        list.KeyDown("End");
        var options = cut.FindAll("[role=option]");
        Assert.NotEmpty(options[1].Id!);
        Assert.Equal(options[1].Id, list.GetAttribute("aria-activedescendant"));
        list.KeyDown("Enter");
        cut.Find("[role=option]").Click();
        Assert.Empty(cut.FindAll("[aria-selected=true]"));
        cut.Render(p => p.Add(c => c.Items, new[] { "Recife" }));
        Assert.False(list.HasAttribute("aria-activedescendant"));
    }

    [Fact]
    public void Renders_listbox_role_with_base_class()
    {
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b" }));

        var root = cut.Find("div.omni-listbox");
        Assert.Equal("listbox", root.GetAttribute("role"));
        Assert.Contains("omni-listbox-single", root.ClassName);
    }

    [Fact]
    public void Does_not_advertise_multi_selection()
    {
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "a" }));

        var root = cut.Find("div.omni-listbox");
        Assert.DoesNotContain("omni-listbox-multi", root.ClassName);
        Assert.Null(root.GetAttribute("aria-multiselectable"));
    }

    [Fact]
    public void Renders_one_option_per_item()
    {
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b", "c" }));

        Assert.Equal(3, cut.FindAll("div.omni-listbox-item").Count);
    }

    [Fact]
    public void Click_in_single_mode_raises_ValueChanged()
    {
        string? captured = null;
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "a", "b" })
            .Add(c => c.ValueChanged, v => captured = v));

        cut.FindAll("div.omni-listbox-item")[1].Click();
        Assert.Equal("b", captured);
    }

    [Fact]
    public void Disabled_applies_modifier_and_sets_tabindex_minus_one()
    {
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .Add(c => c.Disabled, true));

        Assert.Contains("omni-listbox-disabled", cut.Find("div.omni-listbox").ClassName);
        Assert.Equal("-1", cut.Find("div.omni-listbox").GetAttribute("tabindex"));
    }

    [Fact]
    public void MaxHeight_renders_in_style()
    {
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .Add(c => c.MaxHeight, "400px"));

        Assert.Contains("max-height:400px", cut.Find("div.omni-listbox").GetAttribute("style") ?? "");
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .Add(c => c.Class, "custom-cls"));

        Assert.Contains("custom-cls", cut.Find("div.omni-listbox").ClassName);
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "a" })
            .AddUnmatched("data-testid", "lb"));

        Assert.Equal("lb", cut.Find("div.omni-listbox").GetAttribute("data-testid"));
    }

    [Fact]
    public void KeyDown_ComposingEnterSL06_DoesNotToggle()
    {
        var cut = Render<OmniListBox<string>>(p => p.Add(c => c.Items, new[] { "a" }));
        var list = cut.Find("[role=listbox]");
        list.KeyDown("Home");
        list.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter", IsComposing = true });
        Assert.Null(cut.Instance.Value);
    }

    [Fact]
    public void Click_EquivalentChoiceSL09_PreservesBoundIdentity()
    {
        var cut = Render<OmniListBox<string>>(p => p
            .Add(c => c.Items, new[] { "ANA" })
            .Add(c => c.Value, "Ana")
            .Add(c => c.ValueComparer, StringComparer.OrdinalIgnoreCase));
        cut.Find("[role=option][aria-selected=true]").Click();
        Assert.Equal("Ana", cut.Instance.Value);
    }
}
