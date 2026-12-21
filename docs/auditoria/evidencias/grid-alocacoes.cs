#:sdk Microsoft.NET.Sdk.Web
#:package bunit@2.15.2
#:package AndersonN.Omni.Blazor@0.13.0

using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Omni.Blazor;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

await using var ctx = new BunitContext();
ctx.JSInterop.Mode = JSRuntimeMode.Loose;
ctx.Services.AddOmniComponents();
var sample = new[] { new Linha(1), new Linha(10), new Linha(21), new Linha(2) };
foreach (int size in new[] { 100, 500 })
foreach (var pct in new[] { false, true })
{
    var samples = new List<long>();
    int count = 0;
    for (int iteration = 0; iteration < 6; iteration++)
    {
        RenderFragment columns = b =>
        {
            for (int i = 0; i < size; i++)
            {
                b.OpenComponent<OmniDataGridColumn<Linha>>(0);
                b.AddAttribute(1, "Title", "N" + i);
                b.AddAttribute(2, "PropertyName", "N" + i);
                b.AddAttribute(3, "Property", (Func<Linha, object>)(x => x.N));
                b.AddAttribute(4, "Width", pct && i == 0 ? "10%" : "100px");
                b.CloseComponent();
            }
        };
        var start = GC.GetTotalAllocatedBytes(true);
        var omni = ctx.Render<OmniDataGrid<Linha>>(p => p.Add(c => c.Data, sample).Add(c => c.EditMode, DataGridEditMode.Row)
            .Add(c => c.VirtualizeColumns, true).Add(c => c.Columns, columns));
        if (!pct)
        {
            var edit = omni.Find(".omni-grid-edit-actions button");
            start = GC.GetTotalAllocatedBytes(true);
            await edit.ClickAsync(new());
        }
        var allocated = GC.GetTotalAllocatedBytes(true) - start;
        if (iteration != 0) samples.Add(allocated);
        count = omni.FindAll("tbody tr:first-child td").Count(td => td.TextContent.Trim() == "1");
        omni.Dispose();
    }
    Console.WriteLine($"columns={size} mixed={pct} cells={count} medianBytes={samples.Order().ElementAt(2)}");
}

record Linha(int N);
