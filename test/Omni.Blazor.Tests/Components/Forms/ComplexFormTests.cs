using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Tests.Components.Forms.Validators;

namespace Omni.Blazor.Tests.Components.Forms;

public sealed class ComplexFormTests : TestContextBase
{
    [Fact]
    public async Task NotifyFieldChanged_CyclicLookupChain_PreservesEditedSource()
    {
        var model = new ComplexFormModel();
        var context = new EditContext(model);
        var schema = DataFormSchema<ComplexFormModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Pais, field => field.Select<int>(x => x, x => x.ToString(),
                lookup => lookup.Items([1, 4]).DependsOn(m => m.Cidade).ClearValueOnDependencyChange()))
            .Field(m => m.Estado, field => field.Select<int>(x => x, x => x.ToString(),
                lookup => lookup.Items([2]).DependsOn(m => m.Pais).ClearValueOnDependencyChange()))
            .Field(m => m.Cidade, field => field.Select<int>(x => x, x => x.ToString(),
                lookup => lookup.Items([3]).DependsOn(m => m.Estado).ClearValueOnDependencyChange())));
        var cut = Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        var changes = new List<string>();
        context.OnFieldChanged += (_, e) => changes.Add(e.FieldIdentifier.FieldName);
        model.Pais = 4;
        await cut.InvokeAsync(() => context.NotifyFieldChanged(context.Field(nameof(model.Pais))));
        Assert.Equal((4, 0, 0), (model.Pais, model.Estado, model.Cidade));
        Assert.Equal(["Cidade", "Estado", "Pais"], changes.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task CompareValidator_ReferenceAndTargetReplaced_ReportsOnlyOwnedErrors()
    {
        var context = new EditContext(new object());
        var target = new StubFormComponent("a", "confirmation");
        var other = new StubFormComponent("b", "source");
        var registry = new StubFormRegistry().Register(target).Register(other);
        var external = new ValidationMessageStore(context);
        external.Add(target.FieldIdentifier, "External");
        var cut = Render<OmniCompareValidator>(p => p.AddCascadingValue(context)
            .AddCascadingValue<IOmniFormRegistry>(registry)
            .Add(c => c.Component, "confirmation").Add(c => c.OtherComponent, "source")
            .Add(c => c.Text, "Mismatch").Add(c => c.ShowMessage, true));
        await cut.InvokeAsync(() => context.NotifyFieldChanged(other.FieldIdentifier));
        Assert.Contains("Mismatch", cut.Markup);
        var replacement = new StubFormComponent("b", "confirmation");
        registry.Register(replacement);
        external.Add(replacement.FieldIdentifier, "Another");
        await cut.InvokeAsync(() => context.NotifyFieldChanged(other.FieldIdentifier));
        Assert.Empty(cut.FindAll(".omni-validator-message"));
        Assert.Equal(["Another", "External"], context.GetValidationMessages().Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task ValidateAsync_DebouncedEditDuringRemoteCall_DropsPartialResultImmediately()
    {
        var context = new EditContext(new FormFlowModel());
        var field = context.Field(nameof(FormFlowModel.Nome));
        var external = new ValidationMessageStore(context);
        external.Add(field, "External");
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.ValidationDelay, 60000)
            .Add(c => c.ValidationAsyncWithCancellation, async (_, store, token) =>
            {
                if (++calls != 1) return;
                store.Add(field, "Partial");
                started.SetResult(token);
                await release.Task;
                store.Add(field, "Late");
            }).AddChildContent("form"));
        var token = Xunit.TestContext.Current.CancellationToken;
        var validation = cut.InvokeAsync(() => cut.Instance.ValidateAsync(token));
        var canceled = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        await cut.InvokeAsync(() => context.NotifyFieldChanged(field));
        string[] pending = context.GetValidationMessages().ToArray();
        external.Clear();
        var valid = await cut.InvokeAsync(() => cut.Instance.ValidateAsync(token));
        release.SetResult();
        await validation;
        Assert.True(canceled.IsCancellationRequested);
        Assert.Equal(["External"], pending);
        Assert.True(valid);
        Assert.Equal(2, calls);
        Assert.Empty(context.GetValidationMessages());
    }

    [Fact]
    public async Task ValidateFieldAsync_NestedOwnerReplaced_IgnoresOldResponse()
    {
        var model = new ComplexFormModel();
        var context = new EditContext(model);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var schema = DataFormSchema<ComplexFormModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Cliente.Email, field => field.ValidateAsync((_, _, _) =>
            {
                started.TrySetResult();
                return new(release.Task);
            })));
        var cut = Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        var token = Xunit.TestContext.Current.CancellationToken;
        var validation = cut.Instance.ValidateFieldAsync(m => m.Cliente.Email, token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        model.Cliente = new FormFlowModel { Email = "novo@example.org" };
        cut.Render();
        release.SetResult("Old");
        Assert.Equal(DataFormValidationStatus.Superseded, (await validation).Status);
        Assert.Empty(context.GetValidationMessages());
        Assert.Equal("novo@example.org", cut.Find("input").GetAttribute("value"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FocusFirstInvalidAsync_FieldBecomesUnavailableDuringScroll_AbortsFocus(bool disabled)
    {
        var scroll = JSInterop.SetupVoid("omniBlazor.scrollIntoView", _ => true);
        var model = new FormFlowModel();
        var context = new EditContext(model);
        var external = new ValidationMessageStore(context);
        external.Add(context.Field(nameof(model.Email)), "External");
        var schema = DataFormSchema<FormFlowModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Email, field => field.VisibleWhen(m => m.Visivel)));
        var cut = Render<OmniDataForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        var focus = cut.Instance.FocusFirstInvalidAsync();
        Assert.Single(scroll.Invocations);
        if (disabled) cut.Render(p => p.Add(c => c.Disabled, true));
        else model.Visivel = false;
        scroll.SetVoidResult();
        Assert.False(await focus);
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "omniBlazor.focusElement");
        if (disabled) Assert.Empty(cut.FindAll(".omni-data-form-validation-link"));
    }

    [Fact]
    public async Task ValidateFieldAsync_NestedOwnerReplacedAfterError_ReleasesOldMessageOnly()
    {
        var model = new ComplexFormModel();
        var context = new EditContext(model);
        var external = new ValidationMessageStore(context);
        external.Add(context.Field("Other"), "External");
        var schema = DataFormSchema<ComplexFormModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Cliente.Email, field => field.ValidateAsync((_, _, _) => ValueTask.FromResult<string?>("Old"))));
        var cut = Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        var token = Xunit.TestContext.Current.CancellationToken;
        Assert.True((await cut.Instance.ValidateFieldAsync(m => m.Cliente.Email, token)).IsInvalid);
        model.Cliente = new FormFlowModel { Email = "new@example.org" };
        cut.Render();
        Assert.Equal(["External"], context.GetValidationMessages());
        Assert.Equal("new@example.org", cut.Find("input").GetAttribute("value"));
        Assert.False(cut.Instance.GetFieldState(m => m.Cliente.Email)!.IsTouched);
    }

    [Fact]
    public void Render_DisabledAndEditableErrors_OffersOnlyOperableSummaryLinks()
    {
        var context = new EditContext(new FormFlowModel());
        var external = new ValidationMessageStore(context);
        external.Add(context.Field("Nome"), "Blocked");
        external.Add(context.Field("Email"), "Editable");
        var schema = DataFormSchema<FormFlowModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Nome, field => field.Disabled(true)).Field(m => m.Email));
        var cut = Render<OmniDataForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.Schema, schema).Add(c => c.ShowValidationSummary, true));
        Assert.Contains("Blocked", cut.Find(".omni-data-form-validation-summary[role=alert]").TextContent);
        Assert.Equal("Editable", Assert.Single(cut.FindAll(".omni-data-form-validation-link")).TextContent);
    }

    [Fact]
    public async Task CompareValidator_ContextChanged_ReleasesMessagesAndSubscriptions()
    {
        var previous = new EditContext(new object());
        var current = new EditContext(new object());
        var target = new StubFormComponent("a", "confirmation");
        var registry = new StubFormRegistry().Register(target);
        var cut = Render<CascadingValue<EditContext>>(p => p.Add(c => c.Value, previous)
            .AddCascadingValue<IOmniFormRegistry>(registry)
            .AddChildContent<OmniCompareValidator>(validator => validator
                .Add(c => c.Component, "confirmation").Add(c => c.Value, "b")
                .Add(c => c.Text, "Mismatch")));
        await cut.InvokeAsync(() => previous.Validate());
        Assert.Equal(["Mismatch"], previous.GetValidationMessages());
        var validator = cut.FindComponent<OmniCompareValidator>().Instance;
        cut.Render(p => p.Add(c => c.Value, current)
            .AddChildContent<OmniCompareValidator>(child => child
                .Add(c => c.Component, "confirmation").Add(c => c.Value, "b")
                .Add(c => c.Text, "Mismatch")));
        Assert.Same(validator, cut.FindComponent<OmniCompareValidator>().Instance);
        Assert.Empty(previous.GetValidationMessages());
        await cut.InvokeAsync(() => previous.NotifyFieldChanged(target.FieldIdentifier));
        Assert.Empty(previous.GetValidationMessages());
        await cut.InvokeAsync(() => current.NotifyFieldChanged(target.FieldIdentifier));
        Assert.Equal(["Mismatch"], current.GetValidationMessages());
        registry.UnregisterComponent(target);
        await DisposeComponentsAsync();
        Assert.Empty(current.GetValidationMessages());
    }

    [Fact]
    public async Task ValidateAsync_QueuedEditsThenSubmit_RunsOnlyExplicitValidation()
    {
        var context = new EditContext(new FormFlowModel());
        var calls = 0;
        var submissions = 0;
        var cut = Render<OmniForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.ValidationDelay, 60000)
            .Add(c => c.ValidationAsyncWithCancellation, (_, _, _) =>
            {
                calls++;
                return Task.CompletedTask;
            })
            .Add(c => c.OnValidSubmit, _ => submissions++)
            .AddChildContent("form"));
        await cut.InvokeAsync(() =>
        {
            for (int index = 0; index < 100; index++)
                context.NotifyFieldChanged(context.Field("Nome"));
        });
        Assert.Equal(0, calls);
        await cut.InvokeAsync(() => cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(1, calls);
        Assert.Equal(1, submissions);
    }

    [Fact]
    public async Task FocusFirstInvalidAsync_ErrorResolvedDuringScroll_LeavesFocusAlone()
    {
        var scroll = JSInterop.SetupVoid("omniBlazor.scrollIntoView", _ => true);
        var context = new EditContext(new FormFlowModel());
        var external = new ValidationMessageStore(context);
        external.Add(context.Field("Nome"), "Transient");
        var cut = Render<OmniDataForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context));
        var focus = cut.Instance.FocusFirstInvalidAsync();
        Assert.Single(scroll.Invocations);
        external.Clear();
        scroll.SetVoidResult();
        Assert.False(await focus);
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "omniBlazor.focusElement");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValidateAsync_NestedOwnerReplaced_DiscardsObsoleteFormValidation(bool pending)
    {
        var model = new ComplexFormModel();
        var context = new EditContext(model);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var schema = DataFormSchema<ComplexFormModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Cliente.Email, field => field.ValidateAsync((_, _, _) =>
            {
                started.TrySetResult();
                return new(release.Task);
            })));
        var cut = Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        var token = Xunit.TestContext.Current.CancellationToken;
        var validation = cut.InvokeAsync(() => cut.Instance.ValidateAsync(token));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        if (!pending)
        {
            release.SetResult("Old");
            Assert.False(await validation);
            Assert.Contains("Old", context.GetValidationMessages());
        }
        model.Cliente = new FormFlowModel { Email = "new@example.org" };
        cut.Render();
        if (pending)
        {
            release.SetResult("Old");
            Assert.False(await validation);
        }
        Assert.Empty(context.GetValidationMessages());
    }

    [Fact]
    public void Validate_NestedRequiredOwnerReplaced_RemovesOnlyOldRequiredError()
    {
        var model = new ComplexFormModel();
        model.Cliente.Email = "";
        var context = new EditContext(model);
        var schema = DataFormSchema<ComplexFormModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Cliente.Email, field => field.Required("Missing")));
        var cut = Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        Assert.False(cut.Instance.Validate());
        Assert.Equal(["Missing"], context.GetValidationMessages());
        model.Cliente = new FormFlowModel();
        cut.Render();
        Assert.Empty(context.GetValidationMessages());
        Assert.True(cut.Instance.Validate());
    }
}
