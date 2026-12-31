using Bunit;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Navigation;

public class OmniStepperTests : TestContextBase
{
    [Fact]
    public void Renders_root_with_omni_stepper_class()
    {
        var cut = Render<OmniStepper>();
        Assert.NotNull(cut.Find(".omni-stepper"));
        Assert.NotNull(cut.Find(".omni-stepper-head"));
        Assert.NotNull(cut.Find(".omni-stepper-body"));
        Assert.NotNull(cut.Find(".omni-stepper-foot"));
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniStepper>(p => p.Add(c => c.Class, "my-stepper"));
        Assert.Contains("my-stepper", cut.Find(".omni-stepper").ClassName);
    }

    [Fact]
    public void Forwards_consumer_Style_to_root()
    {
        var cut = Render<OmniStepper>(p => p.Add(c => c.Style, "margin: 8px"));
        Assert.Equal("margin: 8px", cut.Find(".omni-stepper").GetAttribute("style"));
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniStepper>(p => p
            .AddUnmatched("data-testid", "stepper"));
        Assert.Equal("stepper", cut.Find(".omni-stepper").GetAttribute("data-testid"));
    }

    [Fact]
    public void Renders_step_node_per_registered_step()
    {
        var cut = Render<OmniStepper>(p => p
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Account"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Details"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Confirm")));

        var nodes = cut.FindAll(".omni-stepper-node");
        Assert.True(nodes.Count >= 3);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(2, 0)]
    public void Navigate_DisabledIntermediateStep_SkipsInBothDirections(int start, int expected)
    {
        var changes = new List<int>();
        var cut = Render<OmniStepper>(p => p.Add(c => c.ActiveStep, start)
            .Add(c => c.ActiveStepChanged, changes.Add)
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "First"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Unavailable").Add(c => c.Disabled, true))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Last")));
        cut.FindAll(".omni-stepper-foot button")[start == 0 ? 1 : 0].Click();
        Assert.Equal([expected], changes);
        Assert.Equal(expected, cut.Instance.ActiveStep);
    }

    [Fact]
    public void Default_button_texts_render_in_footer()
    {
        var cut = Render<OmniStepper>(p => p
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "A"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "B")));

        var footText = cut.Find(".omni-stepper-foot").TextContent;
        Assert.Contains("Voltar", footText);
        Assert.Contains("Próximo", footText);
    }

    [Fact]
    public void Render_NoStepsNV05_DisablesCompletion()
    {
        var cut = Render<OmniStepper>();
        Assert.All(cut.FindAll(".omni-stepper-foot button"), button => Assert.True(button.HasAttribute("disabled")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Navigate_PendingGuardNV05_SerializesAllTriggers(bool valid)
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var changes = new List<int>();
        var cut = Render<OmniStepper>(p => p.Add(c => c.Linear, false)
            .Add(c => c.ActiveStepChanged, changes.Add)
            .Add(c => c.CanChangeAsync, (from, to, token) =>
            {
                calls++;
                Assert.Equal((0, 1), (from, to));
                return gate.Task;
            })
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "First"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Last")));
        var first = cut.FindAll(".omni-stepper-bubble")[1].ClickAsync(new());
        try
        {
            cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".omni-stepper[aria-busy=true]")));
            Assert.Empty(cut.FindAll("button:not([disabled])"));
            await cut.FindAll(".omni-stepper-compact-dot")[1].ClickAsync(new());
            Assert.Equal(1, calls);
            Assert.Equal(0, cut.Instance.ActiveStep);
        }
        finally
        {
            gate.SetResult(valid);
            await first;
        }

        Assert.Equal(valid ? 1 : 0, cut.Instance.ActiveStep);
        Assert.Equal(valid ? 1 : 0, changes.Count);
        Assert.Empty(cut.FindAll("[aria-busy=true]"));
    }

    [Fact]
    public async Task Navigate_DisposedWhileValidatingNV05_CancelsAndDiscardsLateSuccess()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken pending = default;
        var changes = new List<int>();
        var cut = Render<OmniStepper>(p => p.Add(c => c.Linear, false)
            .Add(c => c.ActiveStepChanged, changes.Add)
            .Add(c => c.CanChangeAsync, (from, to, token) =>
            {
                pending = token;
                return gate.Task;
            })
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "First"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Last")));
        var click = cut.FindAll(".omni-stepper-bubble")[1].ClickAsync(new());
        cut.WaitForAssertion(() => Assert.True(pending.CanBeCanceled));
        await cut.InvokeAsync(cut.Instance.Dispose);
        gate.SetResult(true);
        await click;
        Assert.True(pending.IsCancellationRequested);
        Assert.Empty(changes);
    }

    [Fact]
    public async Task Complete_PendingCallbackNV05_BlocksNavigationUntilFinished()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniStepper>(p => p.Add(c => c.ActiveStep, 1)
            .Add(c => c.OnComplete, () => { calls++; return gate.Task; })
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "First"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Last")));
        var click = cut.FindAll(".omni-stepper-foot button")[1].ClickAsync(new());
        try
        {
            cut.WaitForAssertion(() => Assert.Equal(1, calls));
            Assert.Empty(cut.FindAll("button:not([disabled])"));
            await cut.Find(".omni-stepper-bubble").ClickAsync(new());
            Assert.Equal(1, cut.Instance.ActiveStep);
        }
        finally
        {
            gate.SetResult();
            await click;
        }
        Assert.Single(cut.FindAll(".omni-stepper-foot button:first-child:not([disabled])"));
    }

    [Fact]
    public async Task Navigate_ParentChangesStepNV05_CancelsSupersededGuard()
    {
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken pending = default;
        var changes = new List<int>();
        var cut = Render<OmniStepper>(p => p.Add(c => c.Linear, false)
            .Add(c => c.ActiveStepChanged, changes.Add)
            .Add(c => c.CanChangeAsync, (from, to, token) =>
            {
                pending = token;
                return gate.Task;
            })
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "First"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Second"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "Last")));
        var click = cut.FindAll(".omni-stepper-bubble")[1].ClickAsync(new());
        cut.WaitForAssertion(() => Assert.True(pending.CanBeCanceled));
        cut.Render(p => p.Add(c => c.ActiveStep, 2));
        cut.Render(p => p.Add(c => c.ActiveStep, 0));
        gate.SetResult(true);
        await click;
        Assert.True(pending.IsCancellationRequested);
        Assert.Equal(0, cut.Instance.ActiveStep);
        Assert.Empty(changes);
    }

    [Fact]
    public async Task SkipAsync_OptionalStep_RespectsGuardAndMarksOnlyAcceptedSkip()
    {
        var allowed = false;
        var skipped = new List<int>();
        var cut = Render<OmniStepper>(p => p.Add(c => c.SkipText, "Skip")
            .Add(c => c.CanChangeAsync, (_, _, _) => Task.FromResult(allowed))
            .Add(c => c.OnSkipped, skipped.Add)
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "A").Add(c => c.Optional, true).Add(c => c.Error, "Invalid"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "B")));
        Assert.Equal("Invalid", cut.Find("[role=alert]").TextContent);
        await cut.InvokeAsync(cut.Instance.SkipAsync);
        Assert.Empty(skipped);
        allowed = true;
        cut.FindAll(".omni-stepper-foot button")[1].Click();
        Assert.Equal(0, Assert.Single(skipped));
        Assert.Single(cut.FindAll("li.omni-stepper-skipped"));
        Assert.False(cut.Instance.CanSkip);
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    [Fact]
    public void Actions_CustomFooter_ReplacesStandardButtons()
    {
        var cut = Render<OmniStepper>(p => p.Add(c => c.Actions, x => b => b.AddContent(0, x.CanAdvance ? "Go" : "End"))
            .AddChildContent<OmniStep>(s => s.Add(c => c.Title, "A")));
        Assert.Equal("End", cut.Find(".omni-stepper-foot").TextContent.Trim());
        Assert.Empty(cut.FindAll(".omni-stepper-foot button"));
    }
}
