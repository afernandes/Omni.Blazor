using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Forms;

public sealed class DataFormFlowTests : TestContextBase
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValidateFieldAsync_ConditionalFieldHidden_DiscardsOnlyOwnedErrors(bool pending)
    {
        var model = new FormFlowModel();
        var context = new EditContext(model);
        var external = new ValidationMessageStore(context);
        external.Add(context.Field(nameof(model.Email)), "External");
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var schema = DataFormSchema<FormFlowModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Visivel)
            .Field(m => m.Email, field => field.VisibleWhen(m => m.Visivel)
                .ValidateAsync((_, _, token) =>
                {
                    started.TrySetResult(token);
                    return new ValueTask<string?>(release.Task);
                })));
        var cut = Render<OmniDataForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        var token = Xunit.TestContext.Current.CancellationToken;
        if (!pending) release.SetResult("Owned");
        var validation = cut.Instance.ValidateFieldAsync(m => m.Email, token);
        var observed = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        if (!pending) Assert.Equal(DataFormValidationStatus.Invalid, (await validation).Status);
        model.Visivel = false;
        await cut.InvokeAsync(() => context.NotifyFieldChanged(context.Field(nameof(model.Visivel))));
        if (pending)
        {
            release.SetResult("Owned");
            Assert.Equal(DataFormValidationStatus.Superseded, (await validation).Status);
            Assert.True(observed.IsCancellationRequested);
        }
        Assert.Equal(["External"], context.GetValidationMessages());
        Assert.Equal("ana@example.org", model.Email);
    }

    [Fact]
    public async Task ValidateFieldAsync_InitiallyHidden_SkipsRuleAndPreservesValue()
    {
        var model = new FormFlowModel { Visivel = false };
        var context = new EditContext(model);
        var calls = 0;
        var schema = DataFormSchema<FormFlowModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Visivel)
            .Field(m => m.Email, field => field.VisibleWhen(m => m.Visivel)
                .ValidateAsync((_, _, _) =>
                {
                    calls++;
                    return ValueTask.FromResult<string?>("Owned");
                })));
        var cut = Render<OmniDataForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        var result = await cut.Instance.ValidateFieldAsync(m => m.Email, Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(0, calls);
        Assert.Equal(DataFormValidationStatus.Valid, result.Status);
        Assert.Empty(context.GetValidationMessages());
        var external = new ValidationMessageStore(context);
        external.Add(context.Field(nameof(model.Email)), "External");
        result = await cut.Instance.ValidateFieldAsync(m => m.Email, Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(DataFormValidationStatus.Invalid, result.Status);
        Assert.Equal(["External"], result.Errors);
        Assert.Equal(0, calls);
        Assert.False(context.IsModified());
        Assert.Equal("ana@example.org", model.Email);
    }
}
