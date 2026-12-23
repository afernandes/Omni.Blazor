using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

await using var context = new BunitContext();
context.Services.AddOmniComponents();
context.JSInterop.Mode = JSRuntimeMode.Loose;
var schema = DataGridSchema<KeyValuePair<int, int>>.Create(grid => grid
    .Column(row => row.Value, column => column.Aggregate(AggregateFunction.Sum)));
var read = schema.Columns[0].AggregateProperty
    ?? throw new InvalidOperationException("Missing typed selector for integer schema.");
RenderFragment columns = builder =>
{
    for (int i = 0; i < 8; i++)
    {
        int index = i;
        builder.OpenComponent<OmniDataGridColumn<int>>(0);
        builder.AddAttribute(1, "Title", $"C{index}");
        builder.AddAttribute(2, "PropertyName", $"C{index}");
        builder.AddAttribute(3, "Property", (Func<int, object>)(row => row + index));
        builder.AddAttribute(4, "Aggregate", AggregateFunction.Sum);
        if (args.Contains("--typed"))
            builder.AddAttribute(5, "AggregateProperty", (Func<int, decimal>)(row => read(new(row, row + index))));
        builder.CloseComponent();
    }
};
var totals = Enumerable.Range(0, 8).ToDictionary(i => $"C{i}", i => (object?)123456m);
var data = Enumerable.Range(1, 50000).ToArray();
foreach (bool remote in new[] { false, true })
{
    var grid = context.Render<OmniDataGrid<int>>(p =>
    {
        p.Add(g => g.Columns, columns).Add(g => g.AllowPaging, true)
            .Add(g => g.PageSize, 25).Add(g => g.ShowAggregateRow, true);
        if (remote)
            p.Add(g => g.DataProvider, (query, _) => ValueTask.FromResult(new GridLoadResult<int>(
                Enumerable.Range(query.Skip + 1, query.Top).ToArray(), 1000000, Aggregates: totals)));
        else p.Add(g => g.Data, data);
    });
    var times = new List<double>();
    var bytes = new List<long>();
    for (int i = -10; i < 50; i++)
    {
        long allocation = GC.GetTotalAllocatedBytes(true);
        long start = Stopwatch.GetTimestamp();
        await grid.InvokeAsync(grid.Instance.RefreshAsync);
        if (i < 0) continue;
        times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        bytes.Add(GC.GetTotalAllocatedBytes(true) - allocation);
    }
    if (grid.FindAll("tbody tr").Count != 25 || grid.FindAll(".omni-grid-aggregate-value").Count != 8)
        throw new InvalidOperationException("Expected 25 rows and eight totals.");
    var labels = grid.FindAll(".omni-grid-aggregate-value");
    for (int index = 0; index < 8; index++)
    {
        decimal expected = remote ? 123456m : 1_250_025_000m + index * 50_000m;
        if (labels[index].TextContent.Trim() != expected.ToString("N2", System.Globalization.CultureInfo.CurrentCulture))
            throw new InvalidOperationException($"Unexpected sum in column {index}: {labels[index].TextContent}");
    }
    long medianBytes = bytes.Order().ElementAt(25);
    if (args.Contains("--check"))
    {
        long budget = remote ? 500_000 : args.Contains("--typed") ? 500_000 : 11_000_000;
        if (medianBytes > budget)
            throw new InvalidOperationException($"Median allocation {medianBytes} exceeds {budget} bytes.");
    }
    Console.WriteLine($"remote={remote} median={times.Order().ElementAt(25):F2} ms p95={times.Order().ElementAt(47):F2} ms bytes={medianBytes}");
}
