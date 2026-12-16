using Bunit;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class InputTimingTests : TestContextBase
{
    [Fact]
    public void Numeric_ImmediateValidInputAndCommit_NotifiesOnlyOnce()
    {
        var values = new List<int?>();
        var cut = Render<OmniNumeric<int?>>(p => p
            .Add(c => c.Immediate, true)
            .Add(c => c.Min, 1).Add(c => c.Max, 99)
            .Add(c => c.ValueChanged, values.Add));
        var input = cut.Find("input");
        input.Input("12");
        Assert.Equal(new int?[] { 12 }, values);
        input.Change("12");
        input.Input("-");
        input.Input("invalid");
        input.Input("99999999999999");
        input.Input("100");
        Assert.Single(values);
        input.Change("100");
        input.Input("");
        input.Change("");
        Assert.Equal(new int?[] { 12, 99, null }, values);
    }

    [Fact]
    public void Numeric_ImmediateNonNullableEmpty_PreservesLastValidValue()
    {
        var values = new List<int>();
        var cut = Render<OmniNumeric<int>>(p => p
            .Add(c => c.Immediate, true)
            .Add(c => c.ValueChanged, values.Add));
        var input = cut.Find("input");
        input.Input("8");
        input.Input("");
        input.Change("");
        Assert.Equal(8, cut.Instance.Value);
        Assert.Single(values);
    }

    [Fact]
    public void Numeric_DefaultMode_WaitsForCommit()
    {
        var cut = Render<OmniNumeric<int>>();
        Assert.False(cut.Instance.Immediate);
        cut.Find("input").Change("12");
        Assert.Equal(12, cut.Instance.Value);
    }

    [Fact]
    public void TextBox_DeferredEnterThenBlur_NotifiesOnceBeforeCallbacks()
    {
        var calls = new List<string>();
        var cut = Render<OmniTextBox>(p => p
            .Add(c => c.Immediate, false)
            .Add(c => c.ValueChanged, value => calls.Add($"value={value}"))
            .Add(c => c.OnKeyDown, e => calls.Add(e.Key))
            .Add(c => c.OnBlur, _ => calls.Add("blur")));
        var input = cut.Find("input");
        input.Input("nova");
        Assert.Empty(calls);
        input.KeyDown("Enter");
        input.Blur();
        Assert.Equal(new[] { "value=nova", "Enter", "blur" }, calls);
    }

    [Fact]
    public void TextBox_DeferredBlurAndExternalReset_DiscardsObsoleteDraft()
    {
        var cut = Render<OmniTextBox>(p => p
            .Add(c => c.Value, "original")
            .Add(c => c.Immediate, false));
        cut.Find("input").Input("rascunho");
        cut.Render(p => p.Add(c => c.Value, "externo"));
        cut.Find("input").Blur();
        Assert.Equal("externo", cut.Instance.Value);
        cut.Find("input").Input("");
        cut.Find("input").Blur();
        Assert.Equal("", cut.Instance.Value);
    }

    [Fact]
    public void TextBox_DefaultMode_PublishesEachEdit()
    {
        var cut = Render<OmniTextBox>();
        cut.Find("input").Input("texto");
        Assert.Equal("texto", cut.Instance.Value);
    }
}
