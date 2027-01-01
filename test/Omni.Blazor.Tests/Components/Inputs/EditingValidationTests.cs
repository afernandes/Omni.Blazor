using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public class EditingValidationTests : TestContextBase
{
    [Fact]
    public Task NotifyValidationStateChanged_Numeric_RendersOnlyValidityTransitions()
        => VerifyAsync<OmniNumeric<int>, int>(1);

    [Fact]
    public Task NotifyValidationStateChanged_Password_RendersOnlyValidityTransitions()
        => VerifyAsync<OmniPassword, string>("x");

    [Fact]
    public Task NotifyValidationStateChanged_CheckBox_RendersOnlyValidityTransitions()
        => VerifyAsync<OmniCheckBox, bool>(false);

    [Fact]
    public Task NotifyValidationStateChanged_Switch_RendersOnlyValidityTransitions()
        => VerifyAsync<OmniSwitch, bool>(true);

    [Fact]
    public Task NotifyValidationStateChanged_Select_RendersOnlyValidityTransitions()
        => VerifyAsync<OmniSelect<string>, string>("a");

    [Fact]
    public Task NotifyValidationStateChanged_AutoComplete_RendersOnlyValidityTransitions()
        => VerifyAsync<OmniAutoComplete<string>, string>("a");

    [Fact]
    public Task NotifyValidationStateChanged_MultiSelect_RendersOnlyValidityTransitions()
        // bUnit reports two renders per transition for the composite popover.
        => VerifyAsync<OmniMultiSelect<string>, IEnumerable<string>>(["a"], rendersPerTransition: 2);

    [Fact]
    public Task NotifyValidationStateChanged_DatePicker_RendersOnlyValidityTransitions()
        => VerifyAsync<OmniDatePicker<DateOnly?>, DateOnly?>(new DateOnly(2026, 1, 1));

    private async Task VerifyAsync<TComponent, TValue>(TValue value, int rendersPerTransition = 1)
        where TComponent : FormComponent<TValue>
    {
        var field = new StrongBox<TValue>(value);
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var cut = Render<TComponent>(p => p.AddCascadingValue(context)
            .Add(c => c.Value, value).Add(c => c.ValueExpression, () => field.Value));
        var initial = cut.RenderCount;
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        var unchanged = cut.RenderCount;
        messages.Add(() => field.Value!, "First");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Single(cut.FindAll("[aria-invalid=true]"));
        var invalid = cut.RenderCount;
        messages.Clear();
        messages.Add(() => field.Value!, "Second");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Single(cut.FindAll("[aria-invalid=true]"));
        Assert.Equal(invalid, cut.RenderCount);
        messages.Clear();
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Empty(cut.FindAll("[aria-invalid=true]"));
        Assert.Equal(initial + rendersPerTransition, invalid);
        Assert.Equal(initial, unchanged);
        Assert.Equal(invalid + rendersPerTransition, cut.RenderCount);
    }

    [Fact]
    public async Task NotifyValidationStateChanged_PendingQuery_PreservesSearchAndResults()
    {
        var field = new StrongBox<string>("");
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniAutoComplete<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.ItemsProvider, (_, token) =>
            {
                calls++;
                return new ValueTask<OmniItemsPage<string>>(pending.Task.WaitAsync(token));
            })
            .Add(c => c.DebounceMs, 0).Add(c => c.TextSelector, item => item));
        var input = cut.Find("input");
        var search = input.InputAsync("query");
        cut.WaitForAssertion(() => Assert.Equal(1, calls));
        messages.Add(() => field.Value!, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        pending.SetResult(new(["query result"], 1));
        await search;
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Equal("query result", cut.Find("[role=option]").TextContent.Trim());
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task NotifyValidationStateChanged_CustomLabel_RefreshesMessageWhileInvalid()
    {
        var field = new StrongBox<bool>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var cut = Render<OmniCheckBox>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .AddChildContent(builder => builder.AddContent(0, context.GetValidationMessages().FirstOrDefault())));
        foreach (var message in new[] { "First", "Second" })
        {
            messages.Clear();
            messages.Add(() => field.Value, message);
            await cut.InvokeAsync(context.NotifyValidationStateChanged);
            Assert.Contains(message, cut.Markup);
        }
    }

    [Fact]
    public async Task NotifyValidationStateChanged_PendingSelect_PreservesProviderAndResults()
    {
        var field = new StrongBox<string>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniSelect<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.ItemsProvider, (_, token) =>
            {
                calls++;
                return new ValueTask<OmniItemsPage<string>>(pending.Task.WaitAsync(token));
            }));
        var opening = cut.Find(".omni-select-trigger").ClickAsync(new());
        cut.WaitForAssertion(() => Assert.Equal(1, calls));
        messages.Add(() => field.Value!, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        pending.SetResult(new(["result"], 1));
        await opening;
        Assert.Single(cut.FindAll("[aria-invalid=true]"));
        Assert.Contains("result", cut.Find(".omni-select-option").TextContent);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task NotifyValidationStateChanged_PendingMultiSelect_PreservesProviderAndResults()
    {
        var field = new StrongBox<IEnumerable<string>>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniMultiSelect<string>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.ItemsProvider, (_, token) =>
            {
                calls++;
                return new ValueTask<OmniItemsPage<string>>(pending.Task.WaitAsync(token));
            }));
        var opening = cut.Find(".omni-multiselect-trigger").ClickAsync(new());
        cut.WaitForAssertion(() => Assert.Equal(1, calls));
        messages.Add(() => field.Value!, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        pending.SetResult(new(["result"], 1));
        await opening;
        Assert.Single(cut.FindAll("[aria-invalid=true]"));
        Assert.Contains("result", cut.Find("[role=option]").TextContent);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task NotifyValidationStateChanged_DerivedInput_RefreshesMessageWhileInvalid()
    {
        var field = new StrongBox<bool>();
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var cut = Render<ValidationAwareCheckBox>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value));
        foreach (var message in new[] { "First", "Second" })
        {
            messages.Clear();
            messages.Add(() => field.Value, message);
            await cut.InvokeAsync(context.NotifyValidationStateChanged);
            Assert.Contains(message, cut.Markup);
        }
    }
}
