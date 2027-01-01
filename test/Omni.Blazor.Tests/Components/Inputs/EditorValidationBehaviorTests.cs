using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class EditorValidationBehaviorTests : TestContextBase
{
    [Fact]
    public Task NotifyValidationStateChanged_RecurrenceEditor_ReflectsValidity()
        => VerifyAsync<OmniRecurrenceEditor, RecurrenceRule>(".omni-recurrence-editor");

    [Fact]
    public Task NotifyValidationStateChanged_QtyStepper_ReflectsValidity()
        => VerifyAsync<OmniQtyStepper, int>(".omni-qty-stepper");

    [Fact]
    public Task NotifyValidationStateChanged_Rating_ReflectsValidity()
        => VerifyAsync<OmniRating, double>("[role=slider]");

    [Fact]
    public Task NotifyValidationStateChanged_Slider_ReflectsValidity()
        => VerifyAsync<OmniSlider, double>("[role=slider]");

    [Fact]
    public Task NotifyValidationStateChanged_RadioGroup_ReflectsValidity()
        => VerifyAsync<OmniRadioGroup<string>, string>("[role=radiogroup]");

    [Fact]
    public Task NotifyValidationStateChanged_SecurityCode_ReflectsValidity()
        => VerifyAsync<OmniSecurityCode, string>("input");

    [Fact]
    public Task NotifyValidationStateChanged_TagInput_ReflectsValidity()
        => VerifyAsync<OmniTagInput, IEnumerable<string>>("input");

    [Fact]
    public Task NotifyValidationStateChanged_PromptInput_ReflectsValidity()
        => VerifyAsync<OmniPromptInput, string>("textarea");

    [Fact]
    public Task NotifyValidationStateChanged_SignaturePad_ReflectsValidity()
        => VerifyAsync<OmniSignaturePad, string>("canvas");

    [Fact]
    public Task NotifyValidationStateChanged_VirtualKeyboard_ReflectsValidity()
        => VerifyAsync<OmniVirtualKeyboard, string>("[role=group]");

    [Fact]
    public Task NotifyValidationStateChanged_HtmlEditor_ReflectsValidity()
        => VerifyAsync<OmniHtmlEditor, string>(".omni-he-content");

    [Fact]
    public Task NotifyValidationStateChanged_DataFormLookupEditor_ReflectsValidity()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var view = Render<OmniDataFormLookupEditor<object, string, string>>(p => p.AddCascadingValue(context)
            .Add(c => c.Model, context.Model).Add(c => c.LookupDefinition, EditorValidationHost.Definition)
            .Add(c => c.ValueExpression, () => field.Value));
        return VerifyAsync(view, context, view.Instance.FieldId, "[role=combobox]");
    }

    private Task VerifyAsync<T, TValue>(string selector) where T : FormComponent<TValue>
    {
        var field = new StrongBox<TValue>();
        var context = new EditContext(field);
        var view = Render<T>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value));
        return VerifyAsync(view, context, view.Instance.FieldId, selector);
    }

    private static async Task VerifyAsync<T>(IRenderedComponent<T> view, EditContext context,
        FieldIdentifier field, string selector) where T : IComponent
    {
        var messages = new ValidationMessageStore(context);
        var initial = view.RenderCount;
        await view.InvokeAsync(context.NotifyValidationStateChanged);
        var unchanged = view.RenderCount;
        messages.Add(field, "First");
        await view.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.NotEmpty(view.FindAll(selector));
        Assert.All(view.FindAll(selector), e => Assert.Equal("true", e.GetAttribute("aria-invalid")));
        var invalid = view.RenderCount;
        messages.Clear();
        messages.Add(field, "Second");
        await view.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal(invalid, view.RenderCount);
        messages.Clear();
        await view.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.All(view.FindAll(selector), e => Assert.Null(e.GetAttribute("aria-invalid")));
        Assert.Equal(initial, unchanged);
    }

    [Fact]
    public async Task NotifyValidationStateChanged_RecurrenceDraft_PreservesUnappliedCron()
    {
        var field = new StrongBox<RecurrenceRule>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var cut = Render<OmniRecurrenceEditor>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value).Add(c => c.ShowCron, true));
        const string draft = "30 8 * * MON,FRI";
        cut.Find("input[id$='-expression']").Input(draft);
        messages.Add(cut.Instance.FieldId, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal(draft, cut.Find("input[id$='-expression']").GetAttribute("value"));
        Assert.False(context.IsModified(cut.Instance.FieldId));
    }

    [Fact]
    public async Task NotifyValidationStateChanged_PromptWithMentions_ForwardsInvalidState()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var cut = Render<OmniPromptInput>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.MentionItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<MentionItem>([], 0))));
        messages.Add(cut.Instance.FieldId, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal("true", cut.Find(".omni-mention-input textarea").GetAttribute("aria-invalid"));
        messages.Clear();
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Null(cut.Find(".omni-mention-input textarea").GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task NotifyValidationStateChanged_HtmlSource_IndicatesErrorOnVisibleEditor()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var cut = Render<OmniHtmlEditor>(p => p.AddCascadingValue(context)
            .Add(c => c.Mode, HtmlEditorMode.Source).Add(c => c.ValueExpression, () => field.Value));
        messages.Add(cut.Instance.FieldId, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal("true", cut.Find("textarea").GetAttribute("aria-invalid"));
        Assert.Null(cut.Find(".omni-he-content").GetAttribute("aria-invalid"));
    }

    [Fact]
    public async Task NotifyValidationStateChanged_RadioTemplate_RefreshesCustomMessage()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var cut = Render<OmniRadioGroup<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .AddChildContent(builder => builder.AddContent(0, context.GetValidationMessages().FirstOrDefault())));
        foreach (var message in new[] { "First", "Second" })
        {
            messages.Clear();
            messages.Add(cut.Instance.FieldId, message);
            await cut.InvokeAsync(context.NotifyValidationStateChanged);
            Assert.Contains(message, cut.Markup);
        }
    }

    [Fact]
    public async Task NotifyValidationStateChanged_RangeSlider_UpdatesBothThumbs()
    {
        var field = new StrongBox<double>();
        var context = new EditContext(field);
        var cut = Render<OmniSlider>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.Range, true).Add(c => c.ValueStart, 10).Add(c => c.ValueEnd, 80));
        Assert.Equal(2, cut.FindAll("[role=slider]").Count);
        await VerifyAsync(cut, context, cut.Instance.FieldId, "[role=slider]");
        Assert.Equal(["10", "80"], cut.FindAll("[role=slider]").Select(e => e.GetAttribute("aria-valuenow")));
    }

    [Fact]
    public async Task NotifyValidationStateChanged_ChangedBinding_UsesCurrentField()
    {
        var first = new StrongBox<int>();
        var second = new StrongBox<int>();
        var context = new EditContext(first);
        var messages = new ValidationMessageStore(context);
        messages.Add(() => first.Value, "Required");
        var cut = Render<OmniQtyStepper>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => first.Value));
        Assert.Equal("true", cut.Find(".omni-qty-stepper").GetAttribute("aria-invalid"));
        cut.Render(p => p.Add(c => c.ValueExpression, () => second.Value));
        Assert.Null(cut.Find(".omni-qty-stepper").GetAttribute("aria-invalid"));
        var count = cut.RenderCount;
        messages.Clear();
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal(count, cut.RenderCount);
        messages.Add(() => second.Value, "Required");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal("true", cut.Find(".omni-qty-stepper").GetAttribute("aria-invalid"));
    }
}
