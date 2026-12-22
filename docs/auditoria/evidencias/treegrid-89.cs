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
    .Add(x => x.Virtualize, args.Contains("--virtual"))
    .Add(x => x.Children, i => i % 10 == 0 ? Enumerable.Range(i + 1, 9) : [])
    .Add(x => x.InitiallyExpanded, i => i % 10 == 0)
    .Add(x => x.Columns, (RenderFragment)(builder =>
    {
        builder.OpenComponent<OmniTreeGridColumn<int>>(0);
        builder.AddAttribute(1, "Title", "ID");
        builder.AddAttribute(2, "Property", (Func<int, object>)(i => i));
        builder.CloseComponent();
    })));
var samples = new double[15];
for (int i = -3; i < samples.Length; i++)
{
    long start = Stopwatch.GetTimestamp();
    grid.Render(p => p.Add(x => x.Items, roots.ToArray()));
    var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    if (grid.Instance.VisibleRowCount != 5000) throw new InvalidOperationException();
    if (i >= 0) samples[i] = elapsed;
}
Array.Sort(samples);
Console.WriteLine($"Rows {grid.FindAll(".omni-tree-grid-row").Count}, median {samples[7]:F2} ms, max {samples[^1]:F2} ms");
