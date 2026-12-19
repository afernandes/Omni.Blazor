using System.ComponentModel.DataAnnotations;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Forms;

/// <summary>
/// Behavioural contract for <see cref="OmniForm{TModel}"/>: wraps Blazor's
/// EditForm with auto-attached DataAnnotationsValidator, IsTouched/IsValid/Errors
/// ref-based APIs, custom Validation callbacks, snapshot/restore, and the
/// IOmniFormRegistry cascade.
/// </summary>
public class OmniFormTests : TestContextBase
{
    [Fact]
    public async Task SubmitAsync_ValidatorReplaced_RejectsOldApprovalAndUsesNewRule()
    {
        var context = new EditContext(new Person { Name = "valid" });
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.EditContext, context)
            .Add(c => c.ValidationAsyncWithCancellation, (_, _, token) =>
            {
                started.SetResult(token);
                return release.Task;
            })
            .Add(c => c.OnValidSubmit, _ => calls++)
            .AddChildContent("body"));
        var submit = cut.InvokeAsync(() => cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken));
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        cut.Render(p => p.Add(c => c.ValidationAsyncWithCancellation, (ctx, messages, _) =>
        {
            messages.Add(ctx.Field(nameof(Person.Name)), "new rule");
            return Task.CompletedTask;
        }));
        var cancelled = token.IsCancellationRequested;
        release.SetResult();
        await submit;
        Assert.Equal(0, calls);
        Assert.True(cancelled);
        await cut.InvokeAsync(() => cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(0, calls);
        Assert.Equal("new rule", Assert.Single(context.GetValidationMessages()));
    }

    [Fact]
    public void OnParametersSet_SameRule_PreservesErrorsWithoutNotifyingOnMount()
    {
        var context = new EditContext(new Person { Name = "valid" });
        var notifications = 0;
        context.OnValidationStateChanged += (_, _) => notifications++;
        Action<EditContext, ValidationMessageStore> rule = (ctx, messages) =>
            messages.Add(ctx.Field(nameof(Person.Name)), "rule");
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.EditContext, context)
            .Add(c => c.Validation, rule)
            .AddChildContent("body"));
        Assert.Equal(0, notifications);
        Assert.False(cut.Instance.Validate());
        cut.Render(p => p.Add(c => c.Validation, rule));
        Assert.Equal("rule", Assert.Single(context.GetValidationMessages()));
    }

    [Fact]
    public async Task ValidateAsync_RuleRemoved_ClearsOnlyOwnedMessages()
    {
        var context = new EditContext(new Person { Name = "valid" });
        var external = new ValidationMessageStore(context);
        external.Add(context.Field(nameof(Person.Name)), "external");
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.EditContext, context)
            .Add(c => c.Validation, (ctx, messages) => messages.Add(ctx.Field(nameof(Person.Name)), "old"))
            .AddChildContent("body"));
        await cut.InvokeAsync(() => cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken));
        Assert.Contains("old", context.GetValidationMessages());
        cut.Render(p => p.Add(c => c.Validation, null));
        Assert.Equal("external", Assert.Single(context.GetValidationMessages()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SubmitAsync_ContextReplacedDuringSave_ProtectsSameModelUntilCallbackReturns(bool switchRecord)
    {
        var model = new Person { Name = "Original" };
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new List<object>();
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.EditContext, new EditContext(model))
            .Add(c => c.OnValidSubmit, async context =>
            {
                calls.Add(context.Model);
                if (calls.Count == 1)
                {
                    started.SetResult();
                    await release.Task;
                }
            })
            .AddChildContent("body"));

        var first = cut.Find("form").SubmitAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        try
        {
            if (switchRecord)
            {
                cut.Render(p => p.Add(c => c.EditContext, new EditContext(new Person { Name = "Other" })));
                await cut.Find("form").SubmitAsync();
            }
            cut.Render(p => p.Add(c => c.EditContext, new EditContext(model)));
            await cut.Find("form").SubmitAsync();
            Assert.Equal(switchRecord ? 2 : 1, calls.Count);
            Assert.Single(calls, item => ReferenceEquals(item, model));
        }
        finally
        {
            release.SetResult();
            await first;
        }
        await cut.Find("form").SubmitAsync();
        Assert.Equal(2, calls.Count(item => ReferenceEquals(item, model)));
    }

    [Fact]
    public async Task Restore_PendingValidation_DiscardsStaleErrorsAndSubmission()
    {
        var model = new Person { Name = "Original" };
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var submitted = 0;
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.ValidationAsyncWithCancellation, async (context, store, token) =>
            {
                started.SetResult(token);
                await release.Task;
                store.Add(context.Field(nameof(Person.Name)), "stale");
            })
            .Add(c => c.OnInvalidSubmit, _ => submitted++)
            .AddChildContent("body"));
        cut.Instance.Snapshot();
        model.Name = "Edited";
        var attempt = cut.Find("form").SubmitAsync();
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(cut.Instance.Restore);
        release.SetResult();
        await attempt;
        Assert.True(token.IsCancellationRequested);
        Assert.Equal("Original", model.Name);
        Assert.Empty(cut.Instance.Errors);
        Assert.Equal(0, submitted);
    }

    private sealed class Person
    {
        [Required(ErrorMessage = "Name is required.")]
        public string? Name { get; set; }

        [EmailAddress(ErrorMessage = "Email is invalid.")]
        public string? Email { get; set; }
    }

    [Fact]
    public async Task ValidateAsync_OlderPassFinishesAfterValidPass_DoesNotReportSuccess()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, new Person { Name = "valid" })
            .Add(c => c.ValidationAsync, async (_, _) =>
            {
                if (started.TrySetResult()) await release.Task;
            })
            .AddChildContent("body"));

        var previous = cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        var current = await cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        release.SetResult();

        Assert.True(current);
        Assert.False(await previous);
        Assert.True(cut.Instance.IsValid);
    }

    [Fact]
    public async Task SubmitAsync_ValidatorThrows_DiscardsPartialErrorsAndAllowsRetry()
    {
        var attempts = 0;
        var submissions = 0;
        var failure = new InvalidOperationException("Offline");
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, new Person { Name = "valid" })
            .Add(c => c.ValidationAsync, (context, messages) =>
            {
                if (++attempts > 1) return Task.CompletedTask;
                messages.Add(context.Field(nameof(Person.Name)), "Partial error");
                return Task.FromException(failure);
            })
            .Add(c => c.OnValidSubmit, _ => submissions++)
            .Add(c => c.OnInvalidSubmit, _ => submissions++)
            .AddChildContent("body"));

        var reported = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cut.InvokeAsync(() => cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken)));

        Assert.Same(failure, reported);
        Assert.Empty(cut.Instance.Errors);
        Assert.Equal(0, submissions);
        await cut.InvokeAsync(() => cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(1, submissions);
    }

    [Theory]
    [InlineData("edit")]
    [InlineData("context")]
    [InlineData("cancel")]
    public async Task SubmitAsync_ObsoleteValidatorStillRunning_AllowsNewSubmission(string change)
    {
        var context = new EditContext(new Person { Name = "original" });
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var submitted = new List<EditContext>();
        using var source = new CancellationTokenSource();
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.EditContext, context)
            .Add(c => c.ValidationDelay, 60_000)
            .Add(c => c.ValidationAsync, async (_, _) =>
            {
                if (started.TrySetResult()) await release.Task;
            })
            .Add(c => c.OnValidSubmit, submitted.Add)
            .AddChildContent("body"));

        var first = cut.InvokeAsync(() => cut.Instance.SubmitAsync(source.Token));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        if (change == "edit")
        {
            ((Person)context.Model).Name = "new";
            await cut.InvokeAsync(() => context.NotifyFieldChanged(context.Field(nameof(Person.Name))));
        }
        else if (change == "context")
        {
            context = new EditContext(new Person { Name = "other" });
            cut.Render(p => p.Add(c => c.EditContext, context));
        }
        else
        {
            await source.CancelAsync();
        }

        await cut.InvokeAsync(() => cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken));
        release.SetResult();
        await first;

        Assert.Same(context, Assert.Single(submitted));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ResetAsync_ModelChanged_DoesNotRestorePreviousRecord(bool typed)
    {
        var first = new Person { Name = "first" };
        var second = new Person { Name = "second" };
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, first)
            .Add(c => c.SnapshotFactory, typed ? person => new Person { Name = person.Name } : null)
            .AddChildContent("body"));
        cut.Instance.Snapshot();
        cut.Render(p => p.Add(c => c.Model, second));

        await cut.InvokeAsync(cut.Instance.ResetAsync);

        Assert.Equal("second", second.Name);
    }

    [Fact]
    public async Task SubmitAsync_HandlerThrows_ReleasesSubmissionForRetry()
    {
        var attempts = 0;
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, new Person { Name = "valid" })
            .Add(c => c.OnValidSubmit, _ =>
            {
                if (++attempts == 1) throw new InvalidOperationException("Offline");
            })
            .AddChildContent("body"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cut.InvokeAsync(() => cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken)));
        await cut.InvokeAsync(() => cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken));

        Assert.Equal(2, attempts);
    }

    [Theory]
    [InlineData("model")]
    [InlineData("reset")]
    [InlineData("edit")]
    [InlineData("dispose")]
    [InlineData("cancel")]
    [InlineData("validate")]
    public async Task SubmitAsync_ValidationInvalidated_DoesNotSubmitOrRestoreStaleErrors(string change)
    {
        var model = new Person { Name = "first" };
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var source = new CancellationTokenSource();
        var submitted = new List<EditContext>();
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.ValidationDelay, 60_000)
            .Add(c => c.OnValidSubmit, submitted.Add)
            .Add(c => c.OnInvalidSubmit, submitted.Add)
            .Add(c => c.ValidationAsyncWithCancellation, async (context, messages, token) =>
            {
                if (!started.TrySetResult(token)) return;
                await finish.Task;
                messages.Add(context.Field(nameof(Person.Name)), "Stale error");
            })
            .AddChildContent("body"));
        var form = cut.Instance;
        var original = form.CurrentEditContext!;
        var submit = cut.InvokeAsync(() => form.SubmitAsync(source.Token));
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

        switch (change)
        {
            case "model":
                cut.Render(p => p.Add(c => c.Model, new Person { Name = "second" }));
                break;
            case "reset":
                await cut.InvokeAsync(form.ResetValidation);
                break;
            case "edit":
                model.Name = "changed";
                await cut.InvokeAsync(() => original.NotifyFieldChanged(original.Field(nameof(Person.Name))));
                break;
            case "dispose":
                await form.DisposeAsync();
                break;
            case "cancel":
                await source.CancelAsync();
                break;
            case "validate":
                await cut.InvokeAsync(() => form.ValidateAsync(Xunit.TestContext.Current.CancellationToken));
                break;
        }

        finish.SetResult();
        await submit;
        Assert.Empty(submitted);
        Assert.True(token.IsCancellationRequested);
        Assert.Empty(original.GetValidationMessages());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SubmitAsync_DuplicateWhilePending_InvokesOnceAndAllowsNextSubmit(bool validating)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callbacks = 0;
        var validations = 0;
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, new Person { Name = "valid" })
            .Add(c => c.ValidationAsync, async (_, _) =>
            {
                if (++validations == 1 && validating)
                {
                    started.SetResult();
                    await finish.Task;
                }
            })
            .Add(c => c.OnValidSubmit, async _ =>
            {
                if (++callbacks == 1 && !validating)
                {
                    started.SetResult();
                    await finish.Task;
                }
            })
            .AddChildContent("body"));

        var first = cut.Find("form").SubmitAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(() => cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken));
        finish.SetResult();
        await first;

        Assert.Equal(1, callbacks);
        Assert.Equal(1, validations);
        await cut.Find("form").SubmitAsync();
        Assert.Equal(2, callbacks);
    }

    [Fact]
    public async Task ValidateAsync_CanceledBeforeStart_ReturnsFalseWithoutInvokingValidator()
    {
        var calls = 0;
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, new Person { Name = "valid" })
            .Add(c => c.Validation, (_, _) => calls++)
            .AddChildContent("body"));

        Assert.False(await cut.Instance.ValidateAsync(new CancellationToken(canceled: true)));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Render_SemElementoFormETrocaDeContexto_RecriaValidacao()
    {
        var previous = new EditContext(new Person());
        var current = new EditContext(new Person { Name = "Atual" });
        var view = Render<OmniForm<Person>>(p => p
            .Add(x => x.EditContext, previous)
            .Add(x => x.RenderFormElement, false));

        view.Render(p => p.Add(x => x.EditContext, current));

        Assert.Empty(view.FindAll("form"));
        Assert.True(current.Validate());
        ((Person)current.Model).Name = null;
        Assert.False(current.Validate());
        Assert.True(previous.Validate());
    }

    [Fact]
    public void Renders_form_element_with_child_content()
    {
        var model = new Person();

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .AddChildContent("<div data-testid='inside'>body</div>"));

        Assert.NotNull(cut.Find("form"));
        Assert.NotNull(cut.Find("[data-testid='inside']"));
    }

    [Fact]
    public void Accepts_external_EditContext_and_preserves_its_identity()
    {
        var model = new Person { Name = "Anderson", Email = "a@b.com" };
        var editContext = new EditContext(model);
        EditContext? submittedContext = null;
        var cut = Render<OmniForm<Person>>(parameters => parameters
            .Add(component => component.EditContext, editContext)
            .Add(component => component.OnValidSubmit, context => submittedContext = context)
            .AddChildContent("<button type='submit'>Submit</button>"));

        cut.Find("form").Submit();

        Assert.Same(editContext, cut.Instance.CurrentEditContext);
        Assert.Same(editContext, submittedContext);
    }

    [Fact]
    public void Model_and_EditContext_are_mutually_exclusive()
    {
        var model = new Person();
        var editContext = new EditContext(model);

        Exception both = Assert.ThrowsAny<Exception>(() =>
            Render<OmniForm<Person>>(parameters => parameters
                .Add(component => component.Model, model)
                .Add(component => component.EditContext, editContext)));
        Assert.Contains("not both", both.ToString());

        Exception neither = Assert.ThrowsAny<Exception>(() => Render<OmniForm<Person>>());
        Assert.Contains("requires either", neither.ToString());
    }

    [Fact]
    public void External_EditContext_model_must_match_TModel()
    {
        Exception error = Assert.ThrowsAny<Exception>(() =>
            Render<OmniForm<Person>>(parameters => parameters
                .Add(component => component.EditContext, new EditContext(new object()))));

        Assert.Contains(nameof(Person), error.ToString());
    }

    [Fact]
    public void Switching_EditContext_unsubscribes_from_the_previous_instance()
    {
        var firstModel = new Person();
        var secondModel = new Person();
        var first = new EditContext(firstModel);
        var second = new EditContext(secondModel);
        var touchedChanges = new List<bool>();
        var cut = Render<OmniForm<Person>>(parameters => parameters
            .Add(component => component.EditContext, first)
            .Add(component => component.IsTouchedChanged, value => touchedChanges.Add(value))
            .AddChildContent("body"));

        cut.Render(parameters => parameters
            .Add(component => component.EditContext, second)
            .Add(component => component.IsTouchedChanged, value => touchedChanges.Add(value))
            .AddChildContent("body"));

        first.NotifyFieldChanged(new FieldIdentifier(firstModel, nameof(Person.Name)));
        Assert.Empty(touchedChanges);

        second.NotifyFieldChanged(new FieldIdentifier(secondModel, nameof(Person.Name)));
        Assert.Equal([true], touchedChanges);
    }

    [Fact]
    public async Task Switching_EditContext_cancels_pending_validation()
    {
        var first = new EditContext(new Person { Name = "First" });
        var second = new EditContext(new Person { Name = "Second" });
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Func<EditContext, ValidationMessageStore, CancellationToken, Task> validator =
            async (context, _, cancellationToken) =>
            {
                if (!ReferenceEquals(context, first)) return;
                started.TrySetResult();
                try
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    cancelled.TrySetResult();
                    throw;
                }
            };
        var cut = Render<OmniForm<Person>>(parameters => parameters
            .Add(component => component.EditContext, first)
            .Add(component => component.ValidationAsyncWithCancellation, validator)
            .AddChildContent("body"));

        Task pending = cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        await started.Task;
        cut.Render(parameters => parameters
            .Add(component => component.EditContext, second)
            .Add(component => component.ValidationAsyncWithCancellation, validator)
            .AddChildContent("body"));

        await pending;
        Assert.True(cancelled.Task.IsCompleted);
    }

    [Fact]
    public void Auto_attaches_DataAnnotationsValidator_by_default()
    {
        var model = new Person();
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .AddChildContent("<button type='submit'>Submit</button>"));

        // Trigger submit with invalid model — IsValid should be false because
        // DataAnnotationsValidator surfaced [Required] / [EmailAddress] errors.
        cut.Find("form").Submit();

        Assert.False(cut.Instance.IsValid);
        Assert.Contains("Name is required.", cut.Instance.Errors);
    }

    [Fact]
    public void Can_disable_DataAnnotationsValidator()
    {
        var model = new Person();
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.AddDataAnnotationsValidator, false)
            .AddChildContent("<button type='submit'>Submit</button>"));

        cut.Find("form").Submit();

        // No DataAnnotations validator wired → no errors surfaced.
        Assert.True(cut.Instance.IsValid);
        Assert.Empty(cut.Instance.Errors);
    }

    [Fact]
    public void OnValidSubmit_fires_when_model_is_valid()
    {
        var model = new Person { Name = "Anderson", Email = "a@b.com" };
        var fired = 0;

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.OnValidSubmit, (EditContext _) => fired++)
            .AddChildContent("<button type='submit'>Submit</button>"));

        cut.Find("form").Submit();

        Assert.Equal(1, fired);
        Assert.True(cut.Instance.IsValid);
    }

    [Fact]
    public void OnInvalidSubmit_fires_when_model_has_errors()
    {
        var model = new Person(); // Missing required Name.
        var validFired = 0;
        var invalidFired = 0;

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.OnValidSubmit, (EditContext _) => validFired++)
            .Add(c => c.OnInvalidSubmit, (EditContext _) => invalidFired++)
            .AddChildContent("<button type='submit'>Submit</button>"));

        cut.Find("form").Submit();

        Assert.Equal(0, validFired);
        Assert.Equal(1, invalidFired);
    }

    [Fact]
    public void Validate_returns_false_when_model_invalid()
    {
        var model = new Person();
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .AddChildContent("body"));

        Assert.False(cut.Instance.Validate());
        Assert.NotEmpty(cut.Instance.Errors);
    }

    [Fact]
    public void Validate_returns_true_when_model_valid()
    {
        var model = new Person { Name = "Anderson", Email = "a@b.com" };
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .AddChildContent("body"));

        Assert.True(cut.Instance.Validate());
    }

    [Fact]
    public async Task ValidateAsync_runs_custom_async_validator()
    {
        var model = new Person { Name = "Anderson", Email = "a@b.com" };
        var asyncRan = false;

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.ValidationAsync, async (EditContext _, ValidationMessageStore store) =>
            {
                asyncRan = true;
                store.Add(new FieldIdentifier(model, nameof(Person.Name)), "Async error.");
                await Task.CompletedTask;
            })
            .AddChildContent("body"));

        var result = await cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.True(asyncRan);
        Assert.False(result);
        Assert.Contains("Async error.", cut.Instance.Errors);
    }

    [Fact]
    public async Task ValidateAsync_preserves_sync_and_async_messages()
    {
        var model = new Person { Name = "Anderson", Email = "a@b.com" };
        var field = new FieldIdentifier(model, nameof(Person.Name));

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.Validation, (EditContext _, ValidationMessageStore store) =>
                store.Add(field, "Sync error."))
            .Add(c => c.ValidationAsync, (EditContext _, ValidationMessageStore store) =>
            {
                store.Add(field, "Async error.");
                return Task.CompletedTask;
            })
            .AddChildContent("body"));

        var result = await cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.False(result);
        Assert.Contains("Sync error.", cut.Instance.Errors);
        Assert.Contains("Async error.", cut.Instance.Errors);
    }

    [Fact]
    public async Task ValidateAsync_uses_latest_result_when_legacy_validator_completes_out_of_order()
    {
        var model = new Person { Name = "first", Email = "a@b.com" };
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.ValidationAsync, async (EditContext context, ValidationMessageStore store) =>
            {
                var valueAtStart = ((Person)context.Model).Name;
                if (valueAtStart == "first")
                {
                    firstStarted.TrySetResult();
                    await releaseFirst.Task;
                }

                store.Add(
                    new FieldIdentifier(context.Model, nameof(Person.Name)),
                    $"{valueAtStart} error.");
            })
            .AddChildContent("body"));

        var first = cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        await firstStarted.Task;

        model.Name = "second";
        var second = cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        await second;

        releaseFirst.TrySetResult();
        await first;

        Assert.Contains("second error.", cut.Instance.Errors);
        Assert.DoesNotContain("first error.", cut.Instance.Errors);
    }

    [Fact]
    public async Task New_validation_cancels_cancellable_validator()
    {
        var model = new Person { Name = "first", Email = "a@b.com" };
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstCancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.ValidationAsyncWithCancellation,
                async (EditContext context, ValidationMessageStore _, CancellationToken cancellationToken) =>
                {
                    if (((Person)context.Model).Name != "first") return;
                    firstStarted.TrySetResult();
                    try
                    {
                        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        firstCancelled.TrySetResult();
                        throw;
                    }
                })
            .AddChildContent("body"));

        var first = cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        await firstStarted.Task;

        model.Name = "second";
        await cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken);
        await first;

        Assert.True(firstCancelled.Task.IsCompleted);
    }

    [Fact]
    public void Browser_submit_runs_async_validation_before_invalid_callback()
    {
        var model = new Person { Name = "Anderson", Email = "a@b.com" };
        var asyncRan = false;
        var invalidFired = false;

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.ValidationAsync, (EditContext context, ValidationMessageStore store) =>
            {
                asyncRan = true;
                store.Add(new FieldIdentifier(context.Model, nameof(Person.Name)), "Async error.");
                return Task.CompletedTask;
            })
            .Add(c => c.OnInvalidSubmit, (EditContext _) => invalidFired = true)
            .AddChildContent("<button type='submit'>Submit</button>"));

        cut.Find("form").Submit();

        Assert.True(asyncRan);
        Assert.True(invalidFired);
        Assert.Contains("Async error.", cut.Instance.Errors);
    }

    [Fact]
    public void Sync_Validation_callback_runs_on_submit()
    {
        var model = new Person { Name = "Anderson", Email = "a@b.com" };

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.Validation, (EditContext _, ValidationMessageStore store) =>
            {
                store.Add(new FieldIdentifier(model, nameof(Person.Name)), "Custom sync error.");
            })
            .AddChildContent("<button type='submit'>Submit</button>"));

        cut.Find("form").Submit();

        Assert.Contains("Custom sync error.", cut.Instance.Errors);
        Assert.False(cut.Instance.IsValid);
    }

    [Fact]
    public async Task SubmitAsync_invokes_OnValidSubmit_when_valid()
    {
        var model = new Person { Name = "Anderson", Email = "a@b.com" };
        var fired = 0;

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.OnValidSubmit, (EditContext _) => fired++)
            .AddChildContent("body"));

        await cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(1, fired);
    }

    [Fact]
    public async Task SubmitAsync_invokes_OnInvalidSubmit_when_invalid()
    {
        var model = new Person();
        var validFired = 0;
        var invalidFired = 0;

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.OnValidSubmit, (EditContext _) => validFired++)
            .Add(c => c.OnInvalidSubmit, (EditContext _) => invalidFired++)
            .AddChildContent("body"));

        await cut.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(0, validFired);
        Assert.Equal(1, invalidFired);
    }

    [Fact]
    public void ResetValidation_clears_custom_messages()
    {
        var model = new Person { Name = "Anderson", Email = "a@b.com" };
        var ranValidation = false;
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.Validation, (EditContext _, ValidationMessageStore store) =>
            {
                ranValidation = true;
                store.Add(new FieldIdentifier(model, nameof(Person.Name)), "Custom.");
            })
            .AddChildContent("<button type='submit'>Submit</button>"));

        // Trigger sync Validation via submit (which calls EditContext.Validate
        // which fires OnValidationRequested → our custom validator runs).
        cut.Find("form").Submit();
        Assert.True(ranValidation);
        Assert.Contains("Custom.", cut.Instance.Errors);

        cut.Instance.ResetValidation();
        // ResetValidation only clears OmniForm's own store. The
        // DataAnnotationsValidator's store may still have entries, but the
        // *custom* message added via the sync Validation callback is gone.
        Assert.DoesNotContain("Custom.", cut.Instance.Errors);
    }

    [Fact]
    public void Snapshot_and_Restore_round_trip_model_values()
    {
        var model = new Person { Name = "Original", Email = "orig@x.com" };
        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .AddChildContent("body"));

        cut.Instance.Snapshot();
        model.Name = "Mutated";
        model.Email = "mut@x.com";
        cut.Instance.Restore();

        Assert.Equal("Original", model.Name);
        Assert.Equal("orig@x.com", model.Email);
    }

    [Fact]
    public async Task ResetAsync_restores_snapshot_and_resets_touched()
    {
        var model = new Person { Name = "Original", Email = "orig@x.com" };
        var touchedChanges = new List<bool>();

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.IsTouched, true) // start touched
            .Add(c => c.IsTouchedChanged, (bool v) => touchedChanges.Add(v))
            .AddChildContent("body"));

        cut.Instance.Snapshot();
        model.Name = "Mutated";
        await cut.Instance.ResetAsync();

        Assert.Equal("Original", model.Name);
        Assert.Contains(false, touchedChanges); // touched flipped back to false
    }

    [Fact]
    public async Task ResetTouchedAsync_emits_changed_callback()
    {
        var model = new Person();
        var changes = new List<bool>();

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.IsTouched, true)
            .Add(c => c.IsTouchedChanged, (bool v) => changes.Add(v))
            .AddChildContent("body"));

        await cut.Instance.ResetTouchedAsync();

        Assert.Contains(false, changes);
    }

    [Fact]
    public async Task IsTouched_starts_false_and_does_not_fire_on_reset_when_already_false()
    {
        var model = new Person();
        var changes = new List<bool>();

        var cut = Render<OmniForm<Person>>(p => p
            .Add(c => c.Model, model)
            .Add(c => c.IsTouchedChanged, (bool v) => changes.Add(v))
            .AddChildContent("body"));

        await cut.Instance.ResetTouchedAsync();
        Assert.Empty(changes);
    }
}
