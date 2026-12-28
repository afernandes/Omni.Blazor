using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

/// <summary>
/// Behavioural contract for <see cref="OmniNumeric{TValue}"/>: root rendering,
/// size modifiers, spinner buttons, Prefix/Suffix slots, and the cross-cutting splat.
/// </summary>
public class OmniNumericTests : TestContextBase
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Change_OutsideIntegerRange_PreservesPreviousValue(bool step)
    {
        var values = new List<int>();
        var cut = Render<OmniNumeric<int>>(p => p
            .Add(c => c.Value, int.MaxValue)
            .Add(c => c.ValueChanged, values.Add));
        if (step) cut.Find("input").KeyDown("ArrowUp");
        else cut.Find("input").Change("2147483648");
        Assert.Empty(values);
        Assert.Equal(int.MaxValue, cut.Instance.Value);
    }

    [Fact]
    public void StepAsync_DecimalLimit_DoesNotOverflowOrPublishZero()
    {
        var values = new List<decimal>();
        var cut = Render<OmniNumeric<decimal>>(p => p
            .Add(c => c.Value, decimal.MaxValue)
            .Add(c => c.ValueChanged, values.Add));
        cut.Find("input").KeyDown("ArrowUp");
        Assert.Empty(values);
        Assert.Equal(decimal.MaxValue, cut.Instance.Value);
    }

    [Fact]
    public async Task Dispose_AttachPending_DetachesLateRegistration()
    {
        var pending = JSInterop.SetupVoid("omniBlazor.numericAttach", _ => true);
        var cut = Render<OmniNumeric<int>>();
        Assert.Single(pending.Invocations);
        await cut.InvokeAsync(cut.Instance.Dispose);
        await cut.InvokeAsync(() => pending.SetVoidResult());
        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("omniBlazor.numericDetach"));
        cut.Instance.Dispose();
        JSInterop.VerifyInvoke("omniBlazor.numericDetach");
    }

    [Fact]
    public void KeyDown_ComposingArrowOrEnter_DoesNotStepOrCommit()
    {
        var values = new List<int>();
        var cut = Render<OmniNumeric<int>>(p => p.Add(c => c.ValueChanged, values.Add));
        var input = cut.Find("input");
        input.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "ArrowUp", IsComposing = true });
        input.KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter", IsComposing = true });
        Assert.Empty(values);
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "omniBlazor.getInputValue");
    }

    [Fact]
    public void Renders_root_with_input_and_spinner_by_default()
    {
        var cut = Render<OmniNumeric<int>>();

        var root = cut.Find("div.omni-numeric");
        Assert.NotNull(root);
        Assert.NotNull(cut.Find("input.omni-numeric-input"));
        Assert.NotNull(cut.Find("div.omni-numeric-spinner"));
    }

    [Fact]
    public void Attaches_numeric_filters_through_the_inputs_module()
    {
        var cut = Render<OmniNumeric<decimal>>(p => p
            .Add(c => c.Min, 1)
            .Add(c => c.Max, 10));

        var input = cut.Find("input.omni-numeric-input");
        Assert.Null(input.GetAttribute("onkeypress"));
        Assert.Null(input.GetAttribute("onpaste"));

        var invocation = JSInterop.VerifyInvoke("omniBlazor.numericAttach");
        Assert.Equal(false, invocation.Arguments[1]);
        Assert.Equal(1m, invocation.Arguments[3]);
        Assert.Equal(10m, invocation.Arguments[4]);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void AutoDecimalSeparator_forwards_the_requested_fixed_scale(int decimals)
    {
        Render<OmniNumeric<decimal>>(p => p
            .Add(c => c.Decimals, decimals)
            .Add(c => c.AutoDecimalSeparator, true));

        var invocation = JSInterop.VerifyInvoke("omniBlazor.numericAttach");
        Assert.Equal(true, invocation.Arguments[5]);
        Assert.Equal(decimals, invocation.Arguments[6]);
    }

    [Fact]
    public void AutoDecimalSeparator_rejects_a_negative_scale()
    {
        var exception = Assert.ThrowsAny<Exception>(() =>
            Render<OmniNumeric<decimal>>(p => p
                .Add(c => c.Decimals, -1)
                .Add(c => c.AutoDecimalSeparator, true)));

        Assert.Contains("Decimals", exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Interop_unavailable_during_handoff_does_not_break_render_or_schedule_detach()
    {
        JSInterop.SetupVoid("omniBlazor.numericAttach")
            .SetException(new InvalidOperationException("JavaScript interop is unavailable."));

        var cut = Render<OmniNumeric<decimal>>();
        cut.Dispose();

        Assert.DoesNotContain(
            JSInterop.Invocations,
            invocation => invocation.Identifier == "omniBlazor.numericDetach");
    }

    [Theory]
    [InlineData(ComponentSize.Sm, "omni-numeric-sm")]
    [InlineData(ComponentSize.Lg, "omni-numeric-lg")]
    public void Applies_size_modifier(ComponentSize size, string expected)
    {
        var cut = Render<OmniNumeric<int>>(p => p.Add(c => c.Size, size));
        Assert.Contains(expected, cut.Find("div.omni-numeric").ClassName);
    }

    [Fact]
    public void ShowSpinButtons_false_hides_spinner()
    {
        var cut = Render<OmniNumeric<int>>(p => p
            .Add(c => c.ShowSpinButtons, false));

        Assert.Empty(cut.FindAll("div.omni-numeric-spinner"));
    }

    [Fact]
    public void Renders_prefix_and_suffix()
    {
        var cut = Render<OmniNumeric<decimal>>(p => p
            .Add(c => c.Prefix, "R$")
            .Add(c => c.Suffix, "%"));

        Assert.Contains("R$", cut.Find(".omni-numeric-prefix").TextContent);
        Assert.Contains("%", cut.Find(".omni-numeric-suffix").TextContent);
    }

    [Fact]
    public void Disabled_applies_modifier_class()
    {
        var cut = Render<OmniNumeric<int>>(p => p.Add(c => c.Disabled, true));
        Assert.Contains("omni-numeric-disabled", cut.Find("div.omni-numeric").ClassName);
    }

    [Fact]
    public void OnChangeAsync_AlreadyFormatted_PublishesWithoutWritingBack()
    {
        var values = new List<int>();
        var cut = Render<OmniNumeric<int>>(p => p.Add(c => c.ValueChanged, values.Add));
        cut.Find("input").Change("12");
        Assert.Equal(12, Assert.Single(values));
        Assert.DoesNotContain(JSInterop.Invocations,
            call => call.Identifier is "omniBlazor.numericCommit" or "omniBlazor.setInputValue");
    }

    [Fact]
    public void OnChangeAsync_BindingEchoThenParentReset_RestoresOriginalDisplay()
    {
        var cut = Render<OmniNumeric<int>>(p => p.Add(c => c.Value, 1));
        cut.Find("input").Change("012");
        cut.Render(p => p.Add(c => c.Value, 12));

        // The browser owns the edited text. An echo must not produce a second DOM write.
        var commit = JSInterop.VerifyInvoke("omniBlazor.numericCommit");
        Assert.Equal("012", commit.Arguments[1]);
        Assert.Equal("12", commit.Arguments[2]);
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "omniBlazor.setInputValue");

        cut.Render(p => p.Add(c => c.Value, 1));
        Assert.Equal("1", JSInterop.VerifyInvoke("omniBlazor.setInputValue").Arguments[1]);
    }

    [Theory]
    [InlineData("commit")]
    [InlineData("input")]
    [InlineData("parent")]
    [InlineData("disabled")]
    [InlineData("readonly")]
    [InlineData("dispose")]
    public async Task OnChangeAsync_PendingCallbackSuperseded_DoesNotApplyStaleText(string action)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancellation = Xunit.TestContext.Current.CancellationToken;
        var cut = Render<OmniNumeric<int>>(p => p
            .Add(c => c.Immediate, action == "input")
            .Add(c => c.ValueChanged, async value =>
            {
                if (value != 12) return;
                entered.TrySetResult();
                await release.Task.WaitAsync(cancellation);
            }));
        var pending = cut.Find("input").TriggerEventAsync(
            "onchange", new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "012" });
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellation);
            switch (action)
            {
                case "commit":
                    cut.Find("input").Change("023");
                    break;
                case "input":
                    cut.Find("input").Input("23");
                    break;
                case "parent":
                    cut.Render(p => p.Add(c => c.Value, 23));
                    break;
                case "disabled":
                    cut.Render(p => p.Add(c => c.Disabled, true));
                    break;
                case "readonly":
                    cut.Render(p => p.Add(c => c.ReadOnly, true));
                    break;
                case "dispose":
                    await DisposeComponentsAsync();
                    break;
            }
        }
        finally
        {
            release.TrySetResult();
        }
        await pending.WaitAsync(TimeSpan.FromSeconds(5), cancellation);

        if (action != "dispose")
            Assert.Equal(action is "disabled" or "readonly" ? 12 : 23, cut.Instance.Value);
        var commits = JSInterop.Invocations.Where(call => call.Identifier == "omniBlazor.numericCommit");
        if (action == "commit")
            Assert.Equal("23", Assert.Single(commits).Arguments[2]);
        else
            Assert.Empty(commits);
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniNumeric<int>>(p => p.Add(c => c.Class, "custom-cls"));
        Assert.Contains("custom-cls", cut.Find("div.omni-numeric").ClassName);
    }

    [Fact]
    public void Forwards_consumer_Style_to_root()
    {
        var cut = Render<OmniNumeric<int>>(p => p.Add(c => c.Style, "width: 120px"));
        Assert.Equal("width: 120px", cut.Find("div.omni-numeric").GetAttribute("style"));
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniNumeric<int>>(p => p
            .AddUnmatched("data-testid", "num1"));

        Assert.Equal("num1", cut.Find("div.omni-numeric").GetAttribute("data-testid"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Change_FractionalInteger_RejectsInsteadOfRounding(bool immediate)
    {
        var changes = new List<int>();
        var cut = Render<OmniNumeric<int>>(p => p.Add(c => c.Value, 5)
            .Add(c => c.Immediate, immediate).Add(c => c.ValueChanged, changes.Add));
        cut.Find("input").Change("15e-1");
        Assert.Empty(changes);
        Assert.Equal(5, cut.Instance.Value);
    }

    [Theory]
    [InlineData("ArrowUp", 100, 0)]
    [InlineData("ArrowDown", 0, 100)]
    public void StepAsync_FractionalWrap_StaysInsideBounds(string key, int cents, int expected)
    {
        var cut = Render<OmniNumeric<decimal>>(p => p.Add(c => c.Value, cents / 100m)
            .Add(c => c.Min, 0m).Add(c => c.Max, 1m).Add(c => c.Step, 0.25m).Add(c => c.Wrap, true));
        cut.Find("input").KeyDown(key);
        Assert.Equal(expected / 100m, cut.Instance.Value);
    }

    [Theory]
    [InlineData(1005, 100)]
    [InlineData(1015, 102)]
    [InlineData(-1005, -100)]
    public void Render_Midpoint_RoundsDisplayToEvenWithoutMutatingModel(int mills, int cents)
    {
        var cut = Render<OmniNumeric<decimal>>(p => p.Add(c => c.Value, mills / 1000m)
            .Add(c => c.Decimals, 2).Add(c => c.Prefix, "R$"));
        var display = cut.Find("input").GetAttribute("value")!;
        Assert.Equal(cents / 100m, decimal.Parse(display.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(mills / 1000m, cut.Instance.Value);
    }

    [Fact]
    public void Enter_ConsumerRejectsCommit_PropagatesException()
    {
        JSInterop.Setup<string>("omniBlazor.getInputValue", _ => true).SetResult("42");
        var cut = Render<OmniNumeric<int>>(p => p
            .Add(c => c.ValueChanged, (int _) => throw new InvalidOperationException("Rejected edit")));
        var failure = Assert.Throws<InvalidOperationException>(() => cut.Find("input").KeyDown("Enter"));
        Assert.Equal("Rejected edit", failure.Message);
    }

    [Fact]
    public void Render_ChangingScaleOrFormat_RefreshesDisplayWithoutPublishing()
    {
        var values = new List<decimal>();
        var cut = Render<OmniNumeric<decimal>>(p => p.Add(c => c.Value, 12.345m)
            .Add(c => c.Decimals, 3).Add(c => c.ValueChanged, values.Add));
        cut.Render(p => p.Add(c => c.Decimals, 2));
        Assert.Equal("12.34", cut.Find("input").GetAttribute("value")!.Replace(',', '.'));
        cut.Render(p => p.Add(c => c.Format, "000"));
        Assert.Equal("012", cut.Find("input").GetAttribute("value"));
        Assert.Equal(12.345m, cut.Instance.Value);
        Assert.Empty(values);
    }

    [Fact]
    public void Render_ChangingCulture_RefreshesDecimalSeparator()
    {
        var cut = Render<OmniCultureScope>(p => p
            .Add(c => c.Culture, System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))
            .AddChildContent<OmniNumeric<decimal>>(number => number.Add(c => c.Value, 12.5m)));
        Assert.Equal("12,50", cut.Find("input").GetAttribute("value"));
        cut.Render(p => p.Add(c => c.Culture, System.Globalization.CultureInfo.GetCultureInfo("en-US")));
        Assert.Equal("12.50", cut.Find("input").GetAttribute("value"));
    }

    [Theory]
    [InlineData("pt-BR", "12.34")]
    [InlineData("en-US", "12,34")]
    [InlineData("pt-BR", "1,234.56")]
    [InlineData("en-US", "1.234,56")]
    [InlineData("pt-BR", "12 34")]
    [InlineData("en-US", "1,,000")]
    [InlineData("en-US", "1,-")]
    [InlineData("en-US", "1,234,")]
    [InlineData("en-US", "1,234,.56")]
    [InlineData("hi-IN", "123,456,789")]
    [InlineData("en-US", "1e3")]
    public void Change_InvalidGroupingOrExponent_PreservesBoundValue(string culture, string raw)
    {
        var values = new List<decimal?>();
        var cut = Render<OmniCultureScope>(p => p
            .Add(c => c.Culture, System.Globalization.CultureInfo.GetCultureInfo(culture))
            .AddChildContent<OmniNumeric<decimal?>>(n => n.Add(c => c.Immediate, true)
                .Add(c => c.Value, 42m).Add(c => c.ValueChanged, values.Add)));
        cut.Find("input").Input(raw);
        cut.Find("input").Change(raw);
        Assert.Empty(values);
        Assert.Equal(42m, cut.FindComponent<OmniNumeric<decimal?>>().Instance.Value);
    }

    [Theory]
    [InlineData("pt-BR", "-1.234,56", -123456)]
    [InlineData("en-US", "1,234.56", 123456)]
    [InlineData("fr-FR", "1\u202f234,56", 123456)]
    [InlineData("hi-IN", "12,34,567.89", 123456789)]
    [InlineData("pt-BR", " 1234,56 ", 123456)]
    public void Change_LocalizedGroups_PublishesExactValue(string culture, string raw, int cents)
    {
        var values = new List<decimal>();
        var cut = Render<OmniCultureScope>(p => p
            .Add(c => c.Culture, System.Globalization.CultureInfo.GetCultureInfo(culture))
            .AddChildContent<OmniNumeric<decimal>>(n => n.Add(c => c.ValueChanged, values.Add)));
        cut.Find("input").Change(raw);
        Assert.Equal(cents / 100m, Assert.Single(values));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Commit_FractionalStepOrClampOnInteger_DoesNotRoundAcrossBoundary(bool step)
    {
        var published = new List<int>();
        var cut = Render<OmniNumeric<int>>(p => p
            .Add(c => c.Value, 1).Add(c => c.Step, 0.5m)
            .Add(c => c.Max, 1.5m).Add(c => c.ValueChanged, published.Add));
        if (step) cut.Find("input").KeyDown("ArrowUp");
        else cut.Find("input").Change("2");
        Assert.Empty(published);
        Assert.Equal(1, cut.Instance.Value);
    }

    [Fact]
    public void Render_UnchangedEditorOptions_AttachesOnceAndRefreshesOnlyOnChange()
    {
        var cut = Render<OmniNumeric<decimal>>(p => p.Add(c => c.AutoDecimalSeparator, true));
        for (var i = 1; i <= 100; i++)
            cut.Render(p => p.Add(c => c.Value, i));
        JSInterop.VerifyInvoke("omniBlazor.numericAttach");
        cut.Render(p => p.Add(c => c.Decimals, 3));
        cut.Render(p => p.Add(c => c.Max, 1000m));
        cut.Render(p => p.Add(c => c.ShowSpinButtons, false));
        Assert.Equal(3, JSInterop.Invocations.Count(call => call.Identifier == "omniBlazor.numericAttach"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Commit_BindingEchoAndBlur_ValidatesAndPublishesOnce(bool immediate)
    {
        var validations = 0;
        var values = new List<int>();
        var model = new { Quantity = 0 };
        var context = new Microsoft.AspNetCore.Components.Forms.EditContext(model);
        var changes = 0;
        context.OnFieldChanged += (_, _) => changes++;
        var cut = Render<OmniNumeric<int>>(p => p
            .AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => model.Quantity)
            .Add(c => c.Immediate, immediate)
            .Add(c => c.Validation, new Func<int, string?>(_ => { validations++; return null; }))
            .Add(c => c.ValueChanged, values.Add));
        if (immediate) cut.Find("input").Input("12");
        cut.Find("input").Change("12");
        cut.Render(p => p.Add(c => c.Value, 12));
        cut.Find("input").Change("12");
        Assert.Equal(12, Assert.Single(values));
        Assert.Equal(1, changes);
        Assert.Equal(1, validations);
    }
}
