using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Forms;

public sealed class WizardFlowTests : TestContextBase
{
    private static DataFormWizardSchema<FormFlowModel> Schema(
        Func<FormFlowModel, CancellationToken, ValueTask<IReadOnlyList<string>>> rule)
        => DataFormWizardSchema<FormFlowModel>.Create(wizard =>
        {
            wizard.Step("first", "First", DataFormSchema<FormFlowModel>.Create(form =>
                form.AutoGenerateFields(false).Field(m => m.Nome)), step => step.ValidateAsync(rule));
            wizard.Step("last", "Last", DataFormSchema<FormFlowModel>.Create(form =>
                form.AutoGenerateFields(false).Field(m => m.Email)), step => step.VisibleWhen(m => m.Visivel));
        });

    [Fact]
    public async Task CompleteAsync_CurrentStepRule_RunsOncePerAttempt()
    {
        var calls = 0;
        var completed = 0;
        var schema = Schema((_, _) =>
        {
            calls++;
            return ValueTask.FromResult<IReadOnlyList<string>>([]);
        });
        var cut = Render<OmniDataFormWizard<FormFlowModel>>(p => p
            .Add(c => c.Model, new FormFlowModel { Visivel = false })
            .Add(c => c.Schema, schema).Add(c => c.OnCompleted, _ => completed++));
        await cut.InvokeAsync(cut.Instance.CompleteAsync);
        Assert.Equal(1, completed);
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("context")]
    [InlineData("schema")]
    [InlineData("disabled")]
    [InlineData("edit")]
    [InlineData("dispose")]
    public async Task NextAsync_StateChangedWhileRulePending_IgnoresStaleResult(string change)
    {
        var model = new FormFlowModel();
        var context = new EditContext(model);
        var replacement = new EditContext(new FormFlowModel());
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var schema = Schema((_, token) =>
        {
            started.TrySetResult(token);
            return new(release.Task);
        });
        var cut = Render<OmniDataFormWizard<FormFlowModel>>(p => p
            .Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        var move = cut.InvokeAsync(cut.Instance.NextAsync);
        var observed = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        if (change == "context") cut.Render(p => p.Add(c => c.EditContext, replacement));
        else if (change == "schema") cut.Render(p => p.Add(c => c.Schema,
            Schema((_, _) => ValueTask.FromResult<IReadOnlyList<string>>([]))));
        else if (change == "disabled") cut.Render(p => p.Add(c => c.Disabled, true));
        else if (change == "dispose") await DisposeComponentsAsync();
        else
        {
            model.Visivel = false;
            await cut.InvokeAsync(() => context.NotifyFieldChanged(context.Field(nameof(model.Visivel))));
        }
        release.SetResult(["Stale"]);
        await move;
        Assert.Empty(context.GetValidationMessages());
        Assert.Empty(replacement.GetValidationMessages());
        Assert.True(observed.IsCancellationRequested);
    }

    [Fact]
    public async Task NextAsync_ContextReplaced_RemovesOnlyWizardErrors()
    {
        var context = new EditContext(new FormFlowModel());
        var external = new ValidationMessageStore(context);
        external.Add(context.Field("Other"), "External");
        var cut = Render<OmniDataFormWizard<FormFlowModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.Schema, Schema((_, _) => ValueTask.FromResult<IReadOnlyList<string>>(["Owned"]))));
        await cut.InvokeAsync(cut.Instance.NextAsync);
        Assert.Contains("Owned", context.GetValidationMessages());
        cut.Render(p => p.Add(c => c.EditContext, new EditContext(new FormFlowModel())));
        Assert.Equal(["External"], context.GetValidationMessages());
    }

    [Fact]
    public async Task CompleteAsync_InvalidConditionalStepHidden_ClearsOwnedErrorAndAllowsRetry()
    {
        var model = new FormFlowModel();
        var context = new EditContext(model);
        var completed = 0;
        var schema = DataFormWizardSchema<FormFlowModel>.Create(wizard =>
        {
            wizard.Step("first", "First", DataFormSchema<FormFlowModel>.Create(form =>
                form.AutoGenerateFields(false).Field(m => m.Nome)));
            wizard.Step("last", "Last", DataFormSchema<FormFlowModel>.Create(form =>
                form.AutoGenerateFields(false).Field(m => m.Email)), step => step.VisibleWhen(m => m.Visivel)
                .ValidateAsync((_, _) => ValueTask.FromResult<IReadOnlyList<string>>(["Owned"])));
        });
        var cut = Render<OmniDataFormWizard<FormFlowModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.Schema, schema).Add(c => c.ActiveStepIndex, 1).Add(c => c.OnCompleted, _ => completed++));
        await cut.InvokeAsync(cut.Instance.CompleteAsync);
        Assert.Equal(["Owned"], context.GetValidationMessages());
        model.Visivel = false;
        await cut.InvokeAsync(() => context.NotifyFieldChanged(context.Field(nameof(model.Visivel))));
        Assert.Equal("first", cut.Instance.CurrentStep?.Id);
        Assert.Empty(context.GetValidationMessages());
        await cut.InvokeAsync(cut.Instance.CompleteAsync);
        Assert.Equal(1, completed);
    }

    [Fact]
    public async Task NextAsync_TargetHiddenByIndexCallback_DoesNotPublishStaleStep()
    {
        var model = new FormFlowModel();
        var context = new EditContext(model);
        var changes = 0;
        var cut = Render<OmniDataFormWizard<FormFlowModel>>(p => p
            .Add(c => c.EditContext, context)
            .Add(c => c.Schema, Schema((_, _) => ValueTask.FromResult<IReadOnlyList<string>>([])))
            .Add(c => c.ActiveStepIndexChanged, _ =>
            {
                model.Visivel = false;
                context.NotifyFieldChanged(context.Field(nameof(model.Visivel)));
            })
            .Add(c => c.StepChanged, _ => changes++));
        await cut.InvokeAsync(cut.Instance.NextAsync);
        Assert.False(model.Visivel);
        Assert.Equal("first", cut.Instance.CurrentStep?.Id);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task CompleteAsync_EarlierRuleRecovers_RechecksErrorsAfterAllRules()
    {
        var context = new EditContext(new FormFlowModel());
        var valid = false;
        var completed = 0;
        var cut = Render<OmniDataFormWizard<FormFlowModel>>(p => p
            .Add(c => c.EditContext, context)
            .Add(c => c.Schema, Schema((_, _) => ValueTask.FromResult<IReadOnlyList<string>>(valid ? [] : ["Prior"])))
            .Add(c => c.ActiveStepIndex, 1)
            .Add(c => c.OnCompleted, _ => completed++));
        await cut.InvokeAsync(cut.Instance.CompleteAsync);
        Assert.Equal(0, completed);
        Assert.Equal(["Prior"], context.GetValidationMessages());
        valid = true;
        cut.Render(p => p.Add(c => c.ActiveStepIndex, 1));
        await cut.InvokeAsync(cut.Instance.CompleteAsync);
        Assert.Empty(context.GetValidationMessages());
        Assert.Equal(1, completed);
    }
}
