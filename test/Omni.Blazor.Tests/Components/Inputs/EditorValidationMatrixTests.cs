using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class EditorValidationMatrixTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(16)]
    [InlineData(32)]
    public async Task NotifyValidationStateChanged_AllEditorTypes_RendersOnlyAffectedInputs(int rows)
    {
        var context = new EditContext(new object());
        var messages = new ValidationMessageStore(context);
        await using var host = new EditorValidationHost();
        host.Mount(context, rows);
        var counters = host.Counters;
        var targets = host.Targets;
        Assert.Equal(rows * 32, counters.Count);
        Assert.Equal(rows * 2, targets.Count);
        int Renders() => counters.Sum(read => read());
        var initial = Renders();
        await host.Renderer.Dispatcher.InvokeAsync(() =>
        {
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            var bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++)
            {
                messages.Clear();
                if (i % 2 == 0)
                {
                    messages.Add(targets[0], "Required");
                    messages.Add(targets[^1], "Required");
                }
                context.NotifyValidationStateChanged();
            }
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start);
            Xunit.TestContext.Current.TestOutputHelper?.WriteLine(
                $"Editor batch {counters.Count} fields {Renders() - initial} renders, {allocated} bytes, {elapsed.TotalMilliseconds:F2} ms");
        });
        Assert.Equal(20, Renders() - initial);
    }

    [Fact]
    public async Task Dispose_AllEditorTypesWithLiveContext_ReleasesEveryEditor()
    {
        var context = new EditContext(new object());
        var references = new List<WeakReference>();
        await ReleaseEditorsAsync(context, references);
        await Task.Yield();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var retained = references.Where(reference => reference.IsAlive)
            .Select(reference => reference.Target?.GetType().Name).ToArray();
        GC.KeepAlive(context);
        Assert.Equal(32, references.Count);
        Assert.Empty(retained);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task ReleaseEditorsAsync(EditContext context, List<WeakReference> references)
    {
        await using var host = new EditorValidationHost();
        host.Mount(context, 1, references);
        await host.DisposeComponentsAsync();
    }
}
