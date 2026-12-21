using System;
using System.Diagnostics;
using System.Linq;
using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

await using var context = new BunitContext();
context.JSInterop.Mode = JSRuntimeMode.Loose;
context.Services.AddOmniComponents();
var data = Enumerable.Range(0, 50_000).ToArray();
var grid = context.Render<OmniPivotGrid<int>>(p => p
    .Add(x => x.Data, data)
    .Add(x => x.ShowColumnTotals, true)
    .Add(x => x.ShowRowTotals, true)
    .Add(x => x.Rows, Field<OmniPivotRow<int>>(i => i % 100))
    .Add(x => x.Columns, Field<OmniPivotColumn<int>>(i => i / 100 % 10))
    .Add(x => x.Values, Field<OmniPivotValue<int>>(i => 1m)));
var render = new double[30];
var export = new double[30];
for (int i = -5; i < render.Length; i++)
{
    long start = Stopwatch.GetTimestamp();
    grid.Render(p => p.Add(x => x.Data, data));
    double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    start = Stopwatch.GetTimestamp();
    var matrix = grid.Instance.GetExportTable();
    double projection = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    if (matrix.Count != 102 || matrix[0].Length != 12 || Convert.ToDecimal(matrix[^1][^1]) != data.Length)
        throw new InvalidOperationException("Unexpected matrix.");
    if (i < 0) continue;
    render[i] = elapsed;
    export[i] = projection;
}
foreach (var samples in new[] { render, export })
{
    Array.Sort(samples);
    Console.WriteLine($"Median {(samples[14] + samples[15]) / 2:F3} ms, P95 {samples[28]:F3} ms");
}

static RenderFragment Field<T>(Func<int, object> selector) where T : OmniPivotFieldBase<int> => builder =>
{
    builder.OpenComponent<T>(0);
    builder.AddAttribute(1, "Value", selector);
    builder.CloseComponent();
};
