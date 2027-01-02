using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Forms;

public sealed class ComplexFormCollectionTests : TestContextBase
{
    internal static DataFormSchema<ComplexFormModel> CreateSchema()
    {
        var child = DataFormSchema<FormFlowModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Nome, field => field.Required("Missing")));
        return DataFormSchema<ComplexFormModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Contatos, field => field.Collection<FormFlowModel>(collection => collection
                .ItemSchema(child).CreateItem(() => new FormFlowModel()).Reorderable())));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Render_ExternalCollectionChange_UpdatesParentMessages(bool remove)
    {
        var model = new ComplexFormModel { Contatos = [new() { Nome = "" }, new()] };
        var context = new EditContext(model);
        var external = new ValidationMessageStore(context);
        external.Add(context.Field("Other"), "External");
        var cut = Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, CreateSchema()));
        await cut.InvokeAsync(() => cut.Instance.Validate());
        Assert.Contains("Item 1: Missing", context.GetValidationMessages());
        if (remove) model.Contatos.RemoveAt(0);
        else model.Contatos.Reverse();
        cut.Render();
        Assert.Contains("External", context.GetValidationMessages());
        Assert.DoesNotContain("Item 1: Missing", context.GetValidationMessages());
        if (!remove) Assert.Contains("Item 2: Missing", context.GetValidationMessages());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValidateAsync_CollectionRerenderedDuringRemoteCheck_RejectsOnlyObsoleteResults(bool remove)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var child = DataFormSchema<FormFlowModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Nome, field => field.ValidateAsync((_, _, _) =>
            {
                calls++;
                started.TrySetResult();
                return new(release.Task);
            })));
        var schema = DataFormSchema<ComplexFormModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Contatos, field => field.Collection<FormFlowModel>(collection => collection.ItemSchema(child))));
        var model = new ComplexFormModel { Contatos = [new(), new()] };
        var cut = Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.Model, model).Add(c => c.Schema, schema));
        var token = Xunit.TestContext.Current.CancellationToken;
        var pending = cut.InvokeAsync(() => cut.Instance.ValidateAsync(token));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        if (remove) model.Contatos.RemoveAt(0);
        cut.Render();
        release.SetResult("Remote");
        Assert.False(await pending);
        if (remove)
        {
            Assert.Empty(cut.Instance.Errors);
            Assert.Equal(1, calls);
            return;
        }
        Assert.Equal(2, calls);
        Assert.Contains("Item 2: Remote", cut.Instance.Errors);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Render_RemovedItemAfterRemoteValidation_DropsStaleIndexedError(bool useButton)
    {
        var child = DataFormSchema<FormFlowModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Nome, field => field.ValidateAsync((_, _, _) => ValueTask.FromResult<string?>("Remote"))));
        var schema = DataFormSchema<ComplexFormModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Contatos, field => field.Collection<FormFlowModel>(collection => collection.ItemSchema(child))));
        var model = new ComplexFormModel { Contatos = [new()] };
        var context = new EditContext(model);
        var external = new ValidationMessageStore(context);
        external.Add(context.Field(nameof(model.Contatos)), "External");
        var cut = Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context).Add(c => c.Schema, schema));
        Assert.False(await cut.InvokeAsync(() => cut.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken)));
        Assert.Contains("Item 1: Remote", context.GetValidationMessages());
        if (useButton)
            cut.Find(".omni-data-form-collection-actions button").Click();
        else
        {
            model.Contatos.Clear();
            cut.Render();
        }
        Assert.Empty(model.Contatos);
        Assert.Equal(["External"], context.GetValidationMessages());
    }
}
