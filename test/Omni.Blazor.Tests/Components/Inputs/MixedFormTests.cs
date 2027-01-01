using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class MixedFormTests : TestContextBase
{
    private static readonly string[] Options = ["A", "B"];

    [Theory]
    [InlineData(500)]
    [InlineData(1000)]
    public async Task NotifyValidationStateChanged_MixedForm_OnlyChangedFieldsRender(int size)
    {
        var context = new EditContext(new object());
        var messages = new ValidationMessageStore(context);
        var counters = new List<Func<int>>(size);
        var targets = new List<FieldIdentifier>();
        void Add<T>(IRenderedComponent<T> view) where T : IComponent
            => counters.Add(() => view.RenderCount);
        var driver = Render<OmniSwitch>();
        for (int row = 0; row < size / 10; row++)
        {
            var checkBoxListField = new StrongBox<IEnumerable<string>>();
            var checkBoxList = Render<OmniCheckBoxList<string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => checkBoxListField.Value)
                .Add(c => c.Items, Options));
            Add(checkBoxList);
            if (row == 0) targets.Add(checkBoxList.Instance.FieldId);
            var listBoxField = new StrongBox<string>();
            var listBox = Render<OmniListBox<string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => listBoxField.Value)
                .Add(c => c.Items, Options));
            Add(listBox);
            var multiListBoxField = new StrongBox<IEnumerable<string>>();
            var multiListBox = Render<OmniMultiListBox<string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => multiListBoxField.Value)
                .Add(c => c.Items, Options));
            Add(multiListBox);
            var lookupField = new StrongBox<string>();
            var lookup = Render<OmniLookup<string, string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => lookupField.Value)
                .Add(c => c.ValueSelector, x => x).Add(c => c.TextSelector, x => x));
            Add(lookup);
            var multiLookupField = new StrongBox<IEnumerable<string>>();
            var multiLookup = Render<OmniMultiLookup<string, string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => multiLookupField.Value)
                .Add(c => c.ValueSelector, x => x).Add(c => c.TextSelector, x => x));
            Add(multiLookup);
            var entityPickerField = new StrongBox<string>();
            var entityPicker = Render<OmniEntityPicker<string, string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => entityPickerField.Value)
                .Add(c => c.Items, Options).Add(c => c.KeySelector, x => x).Add(c => c.TextSelector, x => x));
            Add(entityPicker);
            var treeSelectField = new StrongBox<IEnumerable<string>>();
            var treeSelect = Render<OmniTreeSelect<string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => treeSelectField.Value));
            Add(treeSelect);
            var treeSelectDropdownField = new StrongBox<IEnumerable<string>>();
            var treeSelectDropdown = Render<OmniTreeSelect<string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => treeSelectDropdownField.Value)
                .Add(c => c.Dropdown, true));
            Add(treeSelectDropdown);
            var colorPickerField = new StrongBox<string>();
            var colorPicker = Render<OmniColorPicker>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => colorPickerField.Value));
            Add(colorPicker);
            var mentionInputField = new StrongBox<string>();
            var mentionInput = Render<OmniMentionInput>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => mentionInputField.Value));
            Add(mentionInput);
            if (row == 0) targets.Add(mentionInput.Instance.FieldId);
        }
        int Renders() => counters.Sum(read => read());
        Assert.Equal(size, counters.Count);
        var initial = Renders();
        await driver.InvokeAsync(() =>
        {
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            var bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++)
            {
                messages.Clear();
                if (i % 2 == 0)
                {
                    foreach (var target in targets) messages.Add(target, "Required");
                }
                context.NotifyValidationStateChanged();
            }
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start);
            Xunit.TestContext.Current.TestOutputHelper?.WriteLine(
                $"Mixed batch {size} fields {Renders() - initial} renders, {allocated} bytes, {elapsed.TotalMilliseconds:F2} ms");
        });
        Assert.Equal(20, Renders() - initial);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(1000)]
    public async Task ValidateAsync_MixedEditorsDisposedDuringValidation_RejectsLateErrors(int size)
    {
        var context = new EditContext(new object());
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tokens = new List<CancellationToken>(size);
        var tasks = new List<Task>(size);
        Task<string?> Validate<T>(T value, CancellationToken token)
        {
            tokens.Add(token);
            return pending.Task;
        }

        for (int row = 0; row < size / 2; row++)
        {
            var text = new StrongBox<string>();
            var list = new StrongBox<IEnumerable<string>>();
            var color = Render<OmniColorPicker>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => text.Value)
                .Add(c => c.OnlyValidateIfDirty, false)
                .Add(c => c.Validation, (Func<string?, CancellationToken, Task<string?>>)Validate));
            var checks = Render<OmniCheckBoxList<string>>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => list.Value)
                .Add(c => c.OnlyValidateIfDirty, false)
                .Add(c => c.Validation, (Func<IEnumerable<string>?, CancellationToken, Task<string?>>)Validate));
            tasks.Add(color.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken));
            tasks.Add(checks.Instance.ValidateAsync(Xunit.TestContext.Current.CancellationToken));
        }
        await DisposeComponentsAsync();
        pending.SetResult("Stale");
        await Task.WhenAll(tasks);
        Assert.Equal(size, tokens.Count);
        Assert.All(tokens, token => Assert.True(token.IsCancellationRequested));
        Assert.Empty(context.GetValidationMessages());
    }
}
