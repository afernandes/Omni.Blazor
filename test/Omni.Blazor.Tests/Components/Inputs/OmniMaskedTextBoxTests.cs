using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

/// <summary>
/// Behavioural contract for <see cref="OmniMaskedTextBox"/>: input rendering,
/// mask attribute forwarding, size modifiers, and the cross-cutting splat.
/// </summary>
public class OmniMaskedTextBoxTests : TestContextBase
{
    [Fact]
    public void Render_RequiredMask_ForwardsStyleAndValidationState()
    {
        var value = "";
        var context = new Microsoft.AspNetCore.Components.Forms.EditContext(new object());
        var store = new Microsoft.AspNetCore.Components.Forms.ValidationMessageStore(context);
        var cut = Render<OmniMaskedTextBox>(p => p
            .AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => value)
            .Add(c => c.Mask, "999")
            .Add(c => c.Required, true)
            .Add(c => c.Style, "width:12rem"));

        var input = cut.Find("input");
        Assert.Equal("width:12rem", input.GetAttribute("style"));
        Assert.Equal("true", input.GetAttribute("aria-required"));
        Assert.Null(input.GetAttribute("aria-invalid"));
        store.Add(() => value, "Obrigatório");
        context.NotifyValidationStateChanged();
        cut.WaitForAssertion(() => Assert.Equal("true", input.GetAttribute("aria-invalid")));
    }

    [Fact]
    public void Renders_input_with_base_class()
    {
        var cut = Render<OmniMaskedTextBox>(p => p.Add(c => c.Mask, "999"));
        Assert.Contains("omni-input", cut.Find("input").ClassName);
    }

    [Theory]
    [InlineData(true, "ABC-1234")]
    [InlineData(false, "ABC1234")]
    public void Input_MixedMaskAndExternalReset_RespectsBinding(bool keepMask, string expected)
    {
        string? published = null;
        var cut = Render<OmniMaskedTextBox>(p => p
            .Add(c => c.Mask, "AAA-9999")
            .Add(c => c.KeepMask, keepMask)
            .Add(c => c.ValueChanged, value => published = value));

        cut.Find("input").Input("A1BC-1234");
        Assert.Equal(expected, published);
        cut.Render(p => p.Add(c => c.Value, "XYZ9876"));
        Assert.Equal("XYZ-9876", cut.Find("input").GetAttribute("value"));
        cut.Render(p => p.Add(c => c.Mask, "AAA/9999"));
        Assert.Equal("XYZ/9876", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void Honors_mask_maxlength()
    {
        var cut = Render<OmniMaskedTextBox>(p => p
            .Add(c => c.Mask, "999.999.999-99"));

        Assert.Equal("14", cut.Find("input").GetAttribute("maxlength"));
    }

    [Theory]
    [InlineData(ComponentSize.Sm, "omni-input-sm")]
    [InlineData(ComponentSize.Lg, "omni-input-lg")]
    public void Applies_size_modifier(ComponentSize size, string expected)
    {
        var cut = Render<OmniMaskedTextBox>(p => p
            .Add(c => c.Mask, "999")
            .Add(c => c.Size, size));

        Assert.Contains(expected, cut.Find("input").ClassName);
    }

    [Fact]
    public void Digit_only_mask_sets_numeric_inputmode()
    {
        var cut = Render<OmniMaskedTextBox>(p => p.Add(c => c.Mask, "999.999"));
        Assert.Equal("numeric", cut.Find("input").GetAttribute("inputmode"));
    }

    [Fact]
    public void Mixed_mask_falls_back_to_text_inputmode()
    {
        var cut = Render<OmniMaskedTextBox>(p => p.Add(c => c.Mask, "AAA-999"));
        Assert.Equal("text", cut.Find("input").GetAttribute("inputmode"));
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniMaskedTextBox>(p => p
            .Add(c => c.Mask, "999")
            .Add(c => c.Class, "custom-cls"));

        Assert.Contains("custom-cls", cut.Find("input").ClassName);
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniMaskedTextBox>(p => p
            .Add(c => c.Mask, "999")
            .AddUnmatched("data-testid", "m1"));

        Assert.Equal("m1", cut.Find("input").GetAttribute("data-testid"));
    }

    [Theory]
    [InlineData("C\u0327A\u0301B1234", "ÇÁB-1234", "ÇÁB1234")]
    [InlineData("𐐀AB1234", "𐐀AB-1234", "𐐀AB1234")]
    public void Input_UnicodeLetters_PreservesNormalizedSlots(string text, string display, string clean)
    {
        string? current = null;
        var cut = Render<OmniMaskedTextBox>(p => p.Add(c => c.Mask, "AAA-9999")
            .Add(c => c.ValueChanged, value => current = value));
        cut.Find("input").Input(text);
        Assert.Equal(clean, current);
        Assert.Equal(display, cut.Find("input").GetAttribute("value"));
    }
}
