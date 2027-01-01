using System.Runtime.CompilerServices;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public class EditingScaleTests : TestContextBase
{
    [Theory]
    [InlineData(500)]
    [InlineData(1000)]
    public async Task NotifyValidationStateChanged_LargeForm_RendersTwoFieldsPerEvent(int size)
    {
        var context = new EditContext(new object());
        var messages = new ValidationMessageStore(context);
        var fields = Enumerable.Range(0, size).Select(_ => new StrongBox<bool>()).ToArray();
        var checks = fields.Take(size / 2).Select(field => Render<OmniCheckBox>(p => p
            .AddCascadingValue(context).Add(c => c.ValueExpression, () => field.Value))).ToArray();
        var switches = fields.Skip(size / 2).Select(field => Render<OmniSwitch>(p => p
            .AddCascadingValue(context).Add(c => c.ValueExpression, () => field.Value))).ToArray();
        int Renders() => checks.Sum(c => c.RenderCount) + switches.Sum(c => c.RenderCount);
        var initial = Renders();
        await checks[0].InvokeAsync(() =>
        {
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            var bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++)
            {
                messages.Clear();
                if (i % 2 == 0)
                {
                    messages.Add(() => fields[0].Value, "Required");
                    messages.Add(() => fields[size - 1].Value, "Required");
                }
                context.NotifyValidationStateChanged();
            }
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start);
            Xunit.TestContext.Current.TestOutputHelper?.WriteLine(
                $"Validation batch {size} fields {Renders() - initial} renders, {allocated} bytes, {elapsed.TotalMilliseconds:F2} ms");
        });
        Assert.Equal(20, Renders() - initial);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(1000)]
    public async Task ValidateAsync_DisposeDuringConcurrentValidation_CancelsEveryField(int size)
    {
        var context = new EditContext(new object());
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tokens = new List<CancellationToken>();
        Func<bool, CancellationToken, Task<string?>> validate = (_, token) =>
        {
            tokens.Add(token);
            return pending.Task;
        };
        var tasks = Enumerable.Range(0, size).Select(_ =>
        {
            var field = new StrongBox<bool>();
            var cut = Render<OmniSwitch>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => field.Value)
                .Add(c => c.OnlyValidateIfDirty, false).Add(c => c.Validation, validate));
            return cut.Instance.ValidateAsync();
        }).ToArray();
        await DisposeComponentsAsync();
        pending.SetResult("Stale");
        await Task.WhenAll(tasks);
        Assert.Equal(size, tokens.Count);
        Assert.All(tokens, token => Assert.True(token.IsCancellationRequested));
        Assert.Empty(context.GetValidationMessages());
    }

    [Fact]
    public async Task NotifyValidationStateChanged_LargeSelectionForm_SkipsUnrelatedNotifications()
    {
        var context = new EditContext(new object());
        var options = Enumerable.Range(0, 100).Select(_ => new StrongBox<string>()).ToArray();
        var selects = options.Select(field => Render<OmniSelect<string>>(p => p
            .AddCascadingValue(context).Add(c => c.ValueExpression, () => field.Value))).ToArray();
        var searches = options.Select(field => Render<OmniAutoComplete<string>>(p => p
            .AddCascadingValue(context).Add(c => c.ValueExpression, () => field.Value))).ToArray();
        var multiple = Enumerable.Range(0, 100).Select(_ => new StrongBox<IEnumerable<string>>()).ToArray();
        var choices = multiple.Select(field => Render<OmniMultiSelect<string>>(p => p
            .AddCascadingValue(context).Add(c => c.ValueExpression, () => field.Value))).ToArray();
        int Renders() => selects.Sum(c => c.RenderCount) + searches.Sum(c => c.RenderCount) +
            choices.Sum(c => c.RenderCount);
        var initial = Renders();
        await selects[0].InvokeAsync(() =>
        {
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            var bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++)
                context.NotifyValidationStateChanged();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start);
            Xunit.TestContext.Current.TestOutputHelper?.WriteLine(
                $"Validation batch 300 fields {Renders() - initial} renders, {allocated} bytes, {elapsed.TotalMilliseconds:F2} ms");
        });
        Assert.Equal(initial, Renders());
    }

    [Theory]
    [InlineData(500)]
    [InlineData(1000)]
    public async Task Dispose_LiveEditContext_ReleasesAllInputs(int size)
    {
        var context = new EditContext(new object());
        var references = new List<WeakReference<OmniCheckBox>>(size);
        await MountAndDisposeAsync(context, size, references);
        // Let the renderer unwind its disposal continuation before probing the live context.
        await Task.Yield();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.Equal(size, references.Count);
        var retained = references.Count(reference => reference.TryGetTarget(out _));
        GC.KeepAlive(context);
        Xunit.TestContext.Current.TestOutputHelper?.WriteLine($"Validation lifetime {size} fields {retained} retained");
        Assert.Equal(0, retained);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task MountAndDisposeAsync(EditContext context, int size,
        List<WeakReference<OmniCheckBox>> references)
    {
        await using var scope = new BunitContext();
        for (int i = 0; i < size; i++)
        {
            var field = new StrongBox<bool>();
            var cut = scope.Render<OmniCheckBox>(p => p.AddCascadingValue(context)
                .Add(c => c.ValueExpression, () => field.Value));
            references.Add(new(cut.Instance));
        }
        await scope.DisposeComponentsAsync();
    }
}
