using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public class EditingPickerTests : TestContextBase
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TimeChanged_RebindOrDisposeDuringCallback_DoesNotMarkFieldDirty(bool dispose)
    {
        var first = new StrongBox<TimeOnly>();
        var second = new StrongBox<TimeOnly>();
        var context = new EditContext(first);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniTimePicker>(p => p.AddCascadingValue(context)
            .Add(c => c.TimeExpression, () => first.Value)
            .Add(c => c.TimeChanged, async _ =>
            {
                entered.TrySetResult();
                await release.Task;
            }));
        var hour = cut.FindComponents<OmniNumeric<int>>()[0];
        var edit = cut.InvokeAsync(() => hour.Instance.ValueChanged.InvokeAsync(7));
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
            if (dispose)
                await DisposeComponentsAsync();
            else
                cut.Render(p => p.Add(c => c.TimeExpression, () => second.Value).Add(c => c.Time, new TimeOnly(9, 0)));
        }
        finally
        {
            release.TrySetResult();
        }
        await edit;
        Assert.False(context.IsModified());
        if (!dispose) Assert.Equal(new TimeOnly(9, 0), cut.Instance.Time);
    }

    [Fact]
    public async Task FromChanged_FieldReboundDuringCallback_DoesNotPublishToNewField()
    {
        var first = new StrongBox<DateOnly?>();
        var second = new StrongBox<DateOnly?>();
        var context = new EditContext(first);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var start = new DateOnly(2026, 12, 31);
        var preset = new OmniDateRangePicker.DateRangePreset("Virada", () => (start, start.AddDays(1)));
        var ends = new List<DateOnly?>();
        var cut = Render<OmniDateRangePicker>(p => p.AddCascadingValue(context)
            .Add(c => c.FromExpression, () => first.Value)
            .Add(c => c.Presets, new[] { preset })
            .Add(c => c.FromChanged, async _ =>
            {
                entered.TrySetResult();
                await release.Task;
            }));
        cut.Find(".omni-daterange-input").Click();
        var edit = cut.Find(".omni-daterange-preset").ClickAsync(new());
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
            cut.Render(p => p.Add(c => c.FromExpression, () => second.Value).Add(c => c.ToChanged, ends.Add));
        }
        finally
        {
            release.TrySetResult();
        }
        await edit;
        Assert.Empty(ends);
        Assert.False(context.IsModified());
    }

    [Fact]
    public async Task Input_PartialDateWithValidation_KeepsEditUntilExternalReplacement()
    {
        var field = new StrongBox<DateOnly?>(new DateOnly(2026, 12, 1));
        var context = new EditContext(field);
        var messages = new ValidationMessageStore(context);
        var cut = Render<OmniDatePicker<DateOnly?>>(p => p.AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => field.Value)
            .Add(c => c.Value, field.Value).Add(c => c.DateFormat, "yyyy-MM-dd"));
        cut.Find("input").Input("2026-12-");
        messages.Add(() => field.Value!, "Incomplete");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal("2026-12-", cut.Find("input").GetAttribute("value"));
        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        cut.Render(p => p.Add(c => c.Value, new DateOnly(2027, 1, 1)));
        Assert.Equal("2027-01-01", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task TimeChanged_CurrentField_NotifiesOnce()
    {
        var field = new StrongBox<TimeOnly>();
        var context = new EditContext(field);
        var changes = new List<FieldIdentifier>();
        context.OnFieldChanged += (_, args) => changes.Add(args.FieldIdentifier);
        var cut = Render<OmniTimePicker>(p => p.AddCascadingValue(context)
            .Add(c => c.TimeExpression, () => field.Value)
            .Add(c => c.TimeChanged, value => field.Value = value));
        var hour = cut.FindComponents<OmniNumeric<int>>()[0];
        await cut.InvokeAsync(() => hour.Instance.ValueChanged.InvokeAsync(7));
        Assert.Equal(new TimeOnly(7, 0), field.Value);
        Assert.Equal(FieldIdentifier.Create(() => field.Value), Assert.Single(changes));
    }
}
