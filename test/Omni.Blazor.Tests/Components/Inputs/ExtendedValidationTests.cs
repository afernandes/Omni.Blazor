using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class ExtendedValidationTests : TestContextBase
{
    private static readonly string[] Options = ["A", "B"];

    [Fact]
    public Task NotifyValidationStateChanged_CheckBoxList_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<IEnumerable<string>>();
        var context = new EditContext(field);
        var cut = Render<OmniCheckBoxList<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.Items, Options));
        return VerifyAsync(cut, context, cut.Instance.FieldId, "[role=group]");
    }

    [Fact]
    public Task NotifyValidationStateChanged_ListBox_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var cut = Render<OmniListBox<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.Items, Options));
        return VerifyAsync(cut, context, cut.Instance.FieldId, "[role=listbox]");
    }

    [Fact]
    public Task NotifyValidationStateChanged_MultiListBox_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<IEnumerable<string>>();
        var context = new EditContext(field);
        var cut = Render<OmniMultiListBox<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.Items, Options));
        return VerifyAsync(cut, context, cut.Instance.FieldId, "[role=listbox]");
    }

    [Fact]
    public Task NotifyValidationStateChanged_Lookup_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var cut = Render<OmniLookup<string, string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.ValueSelector, x => x).Add(c => c.TextSelector, x => x));
        return VerifyAsync(cut, context, cut.Instance.FieldId, "[role=combobox]");
    }

    [Fact]
    public Task NotifyValidationStateChanged_MultiLookup_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<IEnumerable<string>>();
        var context = new EditContext(field);
        var cut = Render<OmniMultiLookup<string, string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.ValueSelector, x => x).Add(c => c.TextSelector, x => x));
        return VerifyAsync(cut, context, cut.Instance.FieldId, "[role=combobox]");
    }

    [Fact]
    public Task NotifyValidationStateChanged_EntityPicker_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var cut = Render<OmniEntityPicker<string, string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.Items, Options).Add(c => c.KeySelector, x => x).Add(c => c.TextSelector, x => x));
        return VerifyAsync(cut, context, cut.Instance.FieldId, "[role=combobox]");
    }

    [Fact]
    public Task NotifyValidationStateChanged_TreeSelect_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<IEnumerable<string>>();
        var context = new EditContext(field);
        var cut = Render<OmniTreeSelect<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value));
        return VerifyAsync(cut, context, cut.Instance.FieldId, "[role=tree]");
    }

    [Fact]
    public Task NotifyValidationStateChanged_TreeSelectDropdown_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<IEnumerable<string>>();
        var context = new EditContext(field);
        var cut = Render<OmniTreeSelect<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.Dropdown, true));
        return VerifyAsync(cut, context, cut.Instance.FieldId, ".omni-select-trigger");
    }

    [Fact]
    public Task NotifyValidationStateChanged_ColorPicker_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var cut = Render<OmniColorPicker>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value));
        return VerifyAsync(cut, context, cut.Instance.FieldId, ".omni-colorpicker-trigger");
    }

    [Fact]
    public Task NotifyValidationStateChanged_MentionInput_UpdatesOnlyValidityTransitions()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var cut = Render<OmniMentionInput>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value));
        return VerifyAsync(cut, context, cut.Instance.FieldId, "textarea");
    }

    private static async Task VerifyAsync<T>(IRenderedComponent<T> cut, EditContext context,
        FieldIdentifier field, string selector) where T : IComponent
    {
        var messages = new ValidationMessageStore(context);
        var initial = cut.RenderCount;
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        var unchanged = cut.RenderCount;
        messages.Add(field, "First");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal("true", cut.Find(selector).GetAttribute("aria-invalid"));
        var invalid = cut.RenderCount;
        messages.Clear();
        messages.Add(field, "Second");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal(invalid, cut.RenderCount);
        messages.Clear();
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.NotEqual("true", cut.Find(selector).GetAttribute("aria-invalid"));
        Assert.Equal(initial, unchanged);
        Assert.True(invalid > initial && cut.RenderCount > invalid);
    }

    [Fact]
    public async Task NotifyValidationStateChanged_CustomOption_RefreshesErrorTextWhileInvalid()
    {
        var field = new StrongBox<IEnumerable<string>>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var cut = Render<OmniMultiListBox<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.Items, Options)
            .Add(c => c.ItemTemplate, item => builder =>
                builder.AddContent(0, item + context.GetValidationMessages().FirstOrDefault())));
        foreach (var message in new[] { "First", "Second" })
        {
            messages.Clear();
            messages.Add(cut.Instance.FieldId, message);
            await cut.InvokeAsync(context.NotifyValidationStateChanged);
            Assert.Contains("A" + message, cut.Markup);
        }
    }

    [Fact]
    public async Task OnMentionTextChanged_ValidationDuringSearch_PreservesQueryAndListRelationships()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<OmniItemsPage<MentionItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniMentionInput>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.ItemsProvider, (_, token) =>
            {
                started.TrySetResult();
                return new ValueTask<OmniItemsPage<MentionItem>>(response.Task.WaitAsync(token));
            }));
        var input = cut.Find("textarea");
        Assert.Null(input.GetAttribute("role"));
        Assert.Null(input.GetAttribute("aria-controls"));
        var search = cut.InvokeAsync(() => cut.Instance.OnMentionTextChanged("@An", 3));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        messages.Add(cut.Instance.FieldId, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        response.SetResult(new([new("u1", "Ana")], 1));
        await search;
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Equal(cut.Find("[role=listbox]").Id, input.GetAttribute("aria-controls"));
        Assert.Equal(cut.Find("[role=option]").Id, input.GetAttribute("aria-activedescendant"));
        await cut.InvokeAsync(() => cut.Instance.OnMentionKey("Escape"));
        Assert.Null(input.GetAttribute("aria-controls"));
        Assert.Null(input.GetAttribute("aria-activedescendant"));
    }

    [Fact]
    public async Task NotifyValidationStateChanged_PendingLookup_KeepsRequestAndForwardsError()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var response = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniLookup<string, string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.ValueSelector, x => x).Add(c => c.TextSelector, x => x)
            .Add(c => c.ItemsProvider, (_, token) =>
            {
                calls++;
                return new ValueTask<OmniItemsPage<string>>(response.Task.WaitAsync(token));
            }));
        var opening = cut.Find(".omni-select-trigger").ClickAsync(new());
        cut.WaitForAssertion(() => Assert.Equal(1, calls));
        messages.Add(cut.Instance.FieldId, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        response.SetResult(new(["Result"], 1));
        await opening;
        Assert.Equal("true", cut.Find("[role=combobox]").GetAttribute("aria-invalid"));
        Assert.Contains("Result", cut.Find("[role=option]").TextContent);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task NotifyValidationStateChanged_PendingMultiLookup_KeepsRequestAndForwardsError()
    {
        var field = new StrongBox<IEnumerable<string>>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var response = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniMultiLookup<string, string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.ValueSelector, x => x).Add(c => c.TextSelector, x => x)
            .Add(c => c.ItemsProvider, (_, token) =>
            {
                calls++;
                return new ValueTask<OmniItemsPage<string>>(response.Task.WaitAsync(token));
            }));
        var opening = cut.Find(".omni-multiselect-trigger").ClickAsync(new());
        cut.WaitForAssertion(() => Assert.Equal(1, calls));
        messages.Add(cut.Instance.FieldId, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        response.SetResult(new(["Result"], 1));
        await opening;
        Assert.Equal("true", cut.Find("[role=combobox]").GetAttribute("aria-invalid"));
        Assert.Contains("Result", cut.Find("[role=option]").TextContent);
        Assert.Equal(1, calls);
    }
}
