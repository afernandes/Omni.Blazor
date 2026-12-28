using System.Diagnostics;
using Bunit;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public class SelectionVolumeTests : TestContextBase
{
    [Theory]
    [InlineData(10000)]
    [InlineData(100000)]
    public void Render_ManySelectedValuesSL11_ScansSourceOnce(int count)
    {
        // Warm bUnit, the generic render path and the DOM parser before measuring.
        var warm = Render<OmniMultiSelect<int>>(p => p
            .Add(c => c.Items, new[] { 1, 2 })
            .Add(c => c.Value, new[] { 1 })
            .Add(c => c.ValueSelector, item => item));
        Assert.Single(warm.FindAll(".omni-multiselect-chip"));

        var items = Enumerable.Range(1, count).ToArray();
        var selected = items[^100..];
        var calls = 0;
        var start = GC.GetTotalAllocatedBytes(true);
        var timer = Stopwatch.StartNew();
        var cut = Render<OmniMultiSelect<int>>(p => p
            .Add(c => c.Items, items)
            .Add(c => c.Value, selected)
            .Add(c => c.ValueSelector, item =>
            {
                calls++;
                return item;
            }));
        timer.Stop();
        var bytes = GC.GetTotalAllocatedBytes(true) - start;
        Xunit.TestContext.Current.TestOutputHelper!.WriteLine(
            $"SL11 size={count} projections={calls} bytes={bytes} elapsed={timer.Elapsed.TotalMilliseconds:F2}ms");
        Assert.Equal(100, cut.FindAll(".omni-multiselect-chip").Count);
        Assert.InRange(calls, 1, count);
    }
}
