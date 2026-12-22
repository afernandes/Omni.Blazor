using System;
using System.Diagnostics;
using System.Linq;
using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor;
using Omni.Blazor.Components;

await using var context = new BunitContext();
context.Services.AddOmniComponents();
context.JSInterop.Mode = JSRuntimeMode.Loose;
var roots = Enumerable.Range(0, 500).Select(i => i * 10).ToArray();
var grid = context.Render<OmniTreeGrid<int>>(p => p
    .Add(x => x.Items, roots)
    .Add(x => x.Virtualize, true)
    .Add(x => x.Children, i => i % 10 == 0 ? Enumerable.Range(i + 1, 9) : [])
    .Add(x => x.InitiallyExpanded, i => i % 10 == 0)
    .Add(x => x.Columns, (RenderFragment)(builder =>
    {
        builder.OpenComponent<OmniTreeGridColumn<int>>(0);
        builder.AddAttribute(1, "Title", "ID");
        builder.AddAttribute(2, "Property", (Func<int, object>)(i => i % 3));
        builder.CloseComponent();
    })));
if (args.Contains("--group"))
{
    if (!await grid.InvokeAsync(() => grid.Instance.GroupByColumn("ID"))) throw new InvalidOperationException();
}
var samples = new double[100];
var allocations = new long[samples.Length];
for (int i = -20; i < samples.Length; i++)
{
    long before = GC.GetTotalAllocatedBytes(true);
    long start = Stopwatch.GetTimestamp();
    grid.Render(p => p.Add(x => x.Items, roots.ToArray()));
    var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    if (grid.Instance.VisibleRowCount != 5000) throw new InvalidOperationException();
    if (i >= 0)
    {
        samples[i] = elapsed;
        allocations[i] = GC.GetTotalAllocatedBytes(true) - before;
    }
}
Array.Sort(samples);
Array.Sort(allocations);
Console.WriteLine($"Rows {grid.FindAll(".omni-tree-grid-row").Count}, median {samples[50]:F2} ms, p95 {samples[94]:F2} ms, bytes {allocations[50]}");
