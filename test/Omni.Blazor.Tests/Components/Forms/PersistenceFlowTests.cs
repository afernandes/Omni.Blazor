using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Forms;

public sealed class PersistenceFlowTests : TestContextBase
{
    internal static ComplexFormModel Copy(ComplexFormModel source) => new()
    {
        Cliente = new FormFlowModel { Nome = source.Cliente.Nome },
        Contatos = source.Contatos.Select(item => new FormFlowModel { Nome = item.Nome }).ToList()
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Restore_RepeatedDeepRestore_PreservesOriginalGraph(bool custom)
    {
        var model = new ComplexFormModel { Contatos = [new FormFlowModel { Nome = "Bia" }] };
        Action<ComplexFormModel, ComplexFormModel>? restore = custom ? (target, saved) =>
        {
            target.Cliente = saved.Cliente;
            target.Contatos = saved.Contatos;
        }
        : null;
        var cut = Render<OmniForm<ComplexFormModel>>(p => p.Add(c => c.Model, model)
            .Add(c => c.SnapshotFactory, Copy).Add(c => c.SnapshotRestorer, restore).AddChildContent("form"));
        cut.Instance.Snapshot();
        for (int i = 0; i < 3; i++)
        {
            model.Cliente.Nome = "Edited";
            model.Contatos.Clear();
            await cut.InvokeAsync(cut.Instance.ResetAsync);
            Assert.Equal("Ana", model.Cliente.Nome);
            Assert.Equal("Bia", Assert.Single(model.Contatos).Nome);
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task ResetAsync_CapturedAndUncapturedChanges_RespectsModifiedState(bool capture, bool prior)
    {
        var model = new FormFlowModel();
        var context = new EditContext(model);
        if (prior) context.NotifyFieldChanged(context.Field(nameof(model.Email)));
        var cut = Render<OmniDataForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context));
        if (capture) cut.Instance.Snapshot();
        cut.Find("input[name=Nome]").Input("Edited");
        Assert.True(context.IsModified());
        await cut.InvokeAsync(cut.Instance.ResetAsync);
        Assert.Equal(capture ? "Ana" : "Edited", model.Nome);
        Assert.Equal(model.Nome, cut.Find("input[name=Nome]").GetAttribute("value"));
        Assert.Equal(!capture, context.IsModified(context.Field(nameof(model.Nome))));
        Assert.Equal(prior, context.IsModified(context.Field(nameof(model.Email))));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ValidateFieldAsync_ExplicitCheck_PreservesDirtyStateAndDeliversEvent(bool dirty)
    {
        var model = new FormFlowModel();
        var context = new EditContext(model);
        var field = context.Field(nameof(model.Email));
        if (dirty) context.NotifyFieldChanged(field);
        var changes = 0;
        context.OnFieldChanged += (_, _) => changes++;
        var cut = Render<OmniDataForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context));
        var result = await cut.Instance.ValidateFieldAsync(m => m.Email, Xunit.TestContext.Current.CancellationToken);
        Assert.True(result.IsValid);
        Assert.Equal(1, changes);
        Assert.Equal(dirty, context.IsModified(field));
        Assert.Equal(dirty, cut.Instance.GetFieldState(m => m.Email)!.IsModified);
    }

    [Fact]
    public async Task GraphOptions_DataFormReset_RestoresNestedValueAndClearsModifiedState()
    {
        var model = new ComplexFormModel();
        var context = new EditContext(model);
        var restores = 0;
        var schema = DataFormSchema<ComplexFormModel>.Create(form => form.AutoGenerateFields(false)
            .Field(m => m.Cliente.Nome));
        var cut = Render<OmniDataForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.Schema, schema).Add(c => c.SnapshotFactory, Copy)
            .Add(c => c.SnapshotRestorer, (target, copy) =>
            {
                restores++;
                target.Cliente = copy.Cliente;
                target.Contatos = copy.Contatos;
            }));
        cut.Instance.Snapshot();
        for (int index = 0; index < 2; index++)
        {
            cut.Find("input[name=Nome]").Input("Edited");
            Assert.True(context.IsModified());
            await cut.InvokeAsync(cut.Instance.ResetAsync);
            Assert.Equal("Ana", model.Cliente.Nome);
            Assert.False(context.IsModified());
            Assert.Equal("Ana", cut.Find("input[name=Nome]").GetAttribute("value"));
        }
        Assert.Equal(2, restores);
    }

    [Fact]
    public async Task ResetAsync_ShallowSnapshotWithMutableList_KeepsUnrestoredChangeDirty()
    {
        var model = new ComplexFormModel();
        var context = new EditContext(model);
        var cut = Render<OmniForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context).AddChildContent("form"));
        cut.Instance.Snapshot();
        model.Contatos.Add(new FormFlowModel());
        context.NotifyFieldChanged(context.Field(nameof(model.Contatos)));
        await cut.InvokeAsync(cut.Instance.ResetAsync);
        Assert.Single(model.Contatos);
        Assert.True(context.IsModified());
    }

    [Fact]
    public void Snapshot_FactoryReturnsLiveModel_RejectsAliasedSnapshot()
    {
        var cut = Render<OmniForm<FormFlowModel>>(p => p.Add(c => c.Model, new FormFlowModel())
            .Add(c => c.SnapshotFactory, m => m).AddChildContent("form"));
        Assert.Throws<InvalidOperationException>(cut.Instance.Snapshot);
    }

    [Fact]
    public async Task Restore_RecordReplacedDuringValidation_LeavesNewRecordAndExternalMessagesAlone()
    {
        var old = new FormFlowModel();
        var next = new FormFlowModel { Nome = "New" };
        var replacement = new EditContext(next);
        var external = new ValidationMessageStore(replacement);
        external.Add(replacement.Field("Nome"), "External");
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var submissions = 0;
        var cut = Render<OmniForm<FormFlowModel>>(p => p
            .Add(c => c.EditContext, new EditContext(old))
            .Add(c => c.ValidationAsyncWithCancellation, async (context, store, token) =>
            {
                entered.SetResult(token);
                await release.Task;
                store.Add(context.Field("Nome"), "Old");
            })
            .Add(c => c.OnValidSubmit, _ => submissions++)
            .Add(c => c.OnInvalidSubmit, _ => submissions++)
            .AddChildContent("form"));
        cut.Instance.Snapshot();
        var token = Xunit.TestContext.Current.CancellationToken;
        var submit = cut.InvokeAsync(() => cut.Instance.SubmitAsync(token));
        var pending = await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        cut.Render(p => p.Add(c => c.EditContext, replacement));
        release.SetResult();
        await submit;
        await cut.InvokeAsync(cut.Instance.ResetAsync);
        Assert.True(pending.IsCancellationRequested);
        Assert.Equal(0, submissions);
        Assert.Equal("New", next.Nome);
        Assert.Equal(["External"], replacement.GetValidationMessages());
    }

    [Fact]
    public async Task ResetAsync_PreviouslyModifiedGraph_KeepsUnrelatedChangesAndClearsRestoredScalar()
    {
        var model = new ComplexFormModel();
        var context = new EditContext(model);
        var previous = new FieldIdentifier(model.Cliente, "Nome");
        context.NotifyFieldChanged(previous);
        var cut = Render<OmniForm<ComplexFormModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.SnapshotFactory, Copy).AddChildContent("form"));
        cut.Instance.Snapshot();
        model.Pais = 9;
        context.NotifyFieldChanged(context.Field("Pais"));
        await cut.InvokeAsync(cut.Instance.ResetAsync);
        Assert.True(context.IsModified(previous));
        Assert.False(context.IsModified(context.Field("Pais")));
        Assert.Equal(1, model.Pais);
    }
}
