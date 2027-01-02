using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Tests.Components.Forms;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class GridPersistenceFlowTests : TestContextBase
{
    private const string Save = ".omni-data-grid-form-editor .omni-btn-primary";

    private static DataGridFormSchema<FormFlowModel, string> Schema()
        => DataGridFormSchema<FormFlowModel, string>.Create(crud => crud
            .Key(m => m.Email)
            .Form(DataFormSchema<FormFlowModel>.Create(form => form.AutoGenerateFields(false)
                .Field(m => m.Nome).Field(m => m.Visivel)))
            .Grid(grid => grid.AutoColumnsFromForm(false).Column(m => m.Nome))
            .Create(create => create.Factory(() => new FormFlowModel()))
            .Edit(edit => edit.Clone(m => new FormFlowModel { Nome = m.Nome, Email = m.Email })));

    private IRenderedComponent<OmniDataGridForm<FormFlowModel, string>> Open(
        Func<FormFlowModel, CancellationToken, ValueTask<DataGridFormMutationResult<FormFlowModel>>> persist,
        bool edit = false)
    {
        var provider = new DelegateDataGridFormProvider<FormFlowModel, string>(
            (_, _) => ValueTask.FromResult(new GridLoadResult<FormFlowModel>([new FormFlowModel()], 1)),
            persist, (_, draft, token) => persist(draft, token), (_, _) => throw new InvalidOperationException());
        var cut = Render<OmniDataGridForm<FormFlowModel, string>>(p => p.Add(c => c.Schema, Schema())
            .Add(c => c.Provider, provider).Add(c => c.ConfirmDiscardChanges, true));
        if (edit)
            cut.WaitForElement("tbody button").Click();
        else
            cut.Find(".omni-data-grid-form-create").Click();
        cut.WaitForElement("input[name=Nome]").Input("Bia");
        return cut;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SubmitAsync_PendingPersistence_LocksDraftAndRestoresEditingOnFailure(bool edit)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<DataGridFormMutationResult<FormFlowModel>>(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        var cut = Open((_, _) =>
        {
            calls++;
            started.TrySetResult();
            return new(release.Task);
        }, edit);
        var token = Xunit.TestContext.Current.CancellationToken;
        var saving = cut.Find(Save).ClickAsync(new());
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        var locked = cut.Find("input[name=Nome]").HasAttribute("disabled");
        var form = cut.FindComponent<OmniDataForm<FormFlowModel>>();
        await form.InvokeAsync(() => form.Instance.SubmitAsync(token));
        release.SetResult(DataGridFormMutationResult<FormFlowModel>.ValidationFailed(["Rejected"]));
        await saving.WaitAsync(TimeSpan.FromSeconds(5), token);
        cut.WaitForAssertion(() => Assert.Contains("Rejected", cut.Markup));
        Assert.True(locked);
        Assert.Equal(1, calls);
        Assert.False(cut.Find("input[name=Nome]").HasAttribute("disabled"));
        Assert.Equal("Bia", cut.Find("input[name=Nome]").GetAttribute("value"));
    }

    [Fact]
    public async Task SubmitAsync_DiscardPromptOpen_DoesNotPersistBehindDialog()
    {
        var calls = 0;
        var cut = Open((item, _) =>
        {
            calls++;
            return ValueTask.FromResult(DataGridFormMutationResult<FormFlowModel>.Success(item));
        });
        cut.FindAll(".omni-data-grid-form-editor button").Single(button => button.TextContent.Contains("Cancelar")).Click();
        cut.WaitForElement(".omni-data-grid-form-discard-confirm");
        var form = cut.FindComponent<OmniDataForm<FormFlowModel>>();
        await form.InvokeAsync(() => form.Instance.SubmitAsync(Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(0, calls);
        Assert.Equal("Bia", cut.Find("input[name=Nome]").GetAttribute("value"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FieldResponse_ProviderRejectsAndAcceptsRetry_MapsMessagesToDraft(bool edit)
    {
        int calls = 0;
        var messages = new Dictionary<string, string[]>
        {
            ["nome"] = ["Duplicate", "Invalid name"],
            ["Visivel"] = ["Review"],
            ["Unknown"] = ["General"]
        };
        var failure = DataGridFormMutationResult<FormFlowModel>.ValidationFailedForFields(messages);
        messages["nome"][0] = "Mutated";
        var cut = Open((item, _) => ValueTask.FromResult(++calls == 1
            ? failure : DataGridFormMutationResult<FormFlowModel>.Success(item)), edit);
        var form = cut.FindComponent<OmniDataForm<FormFlowModel>>();
        var context = form.Instance.CurrentEditContext!;
        var name = context.Field("Nome");
        var visible = context.Field("Visivel");
        await cut.Find(Save).ClickAsync(new());
        cut.WaitForAssertion(() =>
        {
            Assert.Equal(["Duplicate", "Invalid name"], context.GetValidationMessages(name));
            Assert.Equal(["Review"], context.GetValidationMessages(visible));
            Assert.Equal("true", cut.Find("input[name=Nome]").GetAttribute("aria-invalid"));
            Assert.Contains("General", cut.Markup);
            Assert.DoesNotContain("General", context.GetValidationMessages());
            Assert.Contains(JSInterop.Invocations, call => call.Identifier == "omniBlazor.focusElement");
        });
        var external = new ValidationMessageStore(context);
        external.Add(name, "External");
        cut.Find("input[name=Nome]").Input("Nova");
        Assert.Equal(["External"], context.GetValidationMessages(name));
        Assert.Equal(["Review"], context.GetValidationMessages(visible));
        external.Clear();
        await cut.Find(Save).ClickAsync(new());
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".omni-data-grid-form-editor")));
        Assert.Equal(2, calls);
        Assert.Empty(context.GetValidationMessages());
    }

    [Fact]
    public void FieldResponse_EmptyAndBlankMessages_RejectsInvalidFailures()
    {
        Assert.Throws<ArgumentNullException>(() =>
            DataGridFormMutationResult<FormFlowModel>.ValidationFailedForFields(null!));
        Assert.Throws<ArgumentException>(() => DataGridFormMutationResult<FormFlowModel>.ValidationFailedForFields(
            new Dictionary<string, string[]> { ["Nome"] = [" ", ""] }));
    }

    [Fact]
    public async Task ValidateFieldAsync_CleanDraft_CancelSkipsDiscardPrompt()
    {
        var items = new List<FormFlowModel> { new() };
        var cut = Render<OmniDataGridForm<FormFlowModel, string>>(p => p.Add(c => c.Schema, Schema())
            .Add(c => c.Items, items).Add(c => c.ConfirmDiscardChanges, true));
        cut.Find(".omni-data-grid-form-create").Click();
        var form = cut.FindComponent<OmniDataForm<FormFlowModel>>();
        await form.InvokeAsync(() => form.Instance.ValidateFieldAsync(m => m.Nome, Xunit.TestContext.Current.CancellationToken));
        cut.FindAll(".omni-data-grid-form-editor button").Single(button => button.TextContent.Contains("Cancelar")).Click();
        Assert.Empty(cut.FindAll(".omni-data-grid-form-discard-confirm"));
        Assert.Empty(cut.FindAll(".omni-data-grid-form-editor"));
        Assert.Single(items);
    }

    [Fact]
    public async Task FieldResponse_RepeatedGeneralAndFieldError_PreservesFailureCallbackWithoutDuplicateKeys()
    {
        var result = DataGridFormMutationResult<FormFlowModel>.ValidationFailedForFields(
            new Dictionary<string, string[]> { [""] = ["Unavailable"], ["Other"] = ["Unavailable"], ["Nome"] = ["Required"] });
        var cut = Open((_, _) => ValueTask.FromResult(result));
        DataGridFormOperationFailedEventArgs<FormFlowModel, string>? failure = null;
        cut.Render(p => p.Add(c => c.OperationFailed, args => failure = args));
        await cut.Find(Save).ClickAsync(new());
        Assert.NotNull(failure);
        Assert.Equal(["Unavailable", "Unavailable", "Required"], failure.Errors);
        Assert.Equal("Required", cut.Find(".omni-data-form-validation-link").TextContent);
        Assert.Contains("Unavailable", cut.Markup);
    }
}
