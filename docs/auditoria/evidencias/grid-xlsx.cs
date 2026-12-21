#:sdk Microsoft.NET.Sdk.Web
#:package bunit@2.15.2
#:project ../../../src/Omni.Blazor.Spreadsheet/Omni.Blazor.Spreadsheet.csproj

using System.Diagnostics;
using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor;
using Omni.Blazor.Components;
using Omni.Blazor.Spreadsheet;

await using var ctx = new BunitContext();
ctx.Services.AddOmniComponents();
ctx.JSInterop.Mode = JSRuntimeMode.Loose;
RenderFragment columns = b =>
{
    for (var column = 0; column < 10; column++)
    {
        var offset = column;
        b.OpenComponent<OmniDataGridColumn<int>>(0);
        b.SetKey(column);
        b.AddAttribute(1, "Title", $"C{column}");
        b.AddAttribute(2, "Property", (Func<int, object>)(n => n * 10 + offset));
        b.CloseComponent();
    }
};
var grid = ctx.Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, columns)
    .Add(g => g.Data, Enumerable.Range(0, 9999).ToArray()).Add(g => g.AllowPaging, true));
for (var iteration = 0; iteration < 6; iteration++)
{
    using var stream = new MemoryStream();
    long start = GC.GetTotalAllocatedBytes(true);
    long clock = Stopwatch.GetTimestamp();
    await grid.InvokeAsync(() => grid.Instance.ExportXlsxAsync(stream));
    var elapsed = Stopwatch.GetElapsedTime(clock);
    long bytes = GC.GetTotalAllocatedBytes(true) - start;
    if (iteration > 0) Console.WriteLine($"bytes={bytes} ms={elapsed.TotalMilliseconds:F1} file={stream.Length}");
}
