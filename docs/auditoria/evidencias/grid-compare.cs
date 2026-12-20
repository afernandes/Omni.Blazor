#:sdk Microsoft.NET.Sdk.Web
#:property ManagePackageVersionsCentrally=false
#:package bunit@2.15.2
#:package Radzen.Blazor@13.8.1
#:project ../../../src/Omni.Blazor/Omni.Blazor.csproj

using System.Diagnostics;
using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor;
using Omni.Blazor.Components;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("grid,rows,columns,virtualized,firstRowCells,medianMs,medianAllocatedBytes");
foreach (var (size, count, window) in new[] { (10, 100, false), (100, 20, false), (100, 20, true), (500, 4, true) })
{
    var data = Enumerable.Range(1, count).Select(n => new Linha(n)).ToArray();
    foreach (var omni in new[] { true, false })
    {
        var times = new List<double>();
        var allocations = new List<long>();
        int cells = 0;
        RenderFragment columns = b =>
        {
            for (int i = 0; i < size; i++)
            {
                if (omni)
                {
                    b.OpenComponent<OmniDataGridColumn<Linha>>(0);
                    b.AddAttribute(1, "PropertyName", "N" + i);
                    b.AddAttribute(2, "Property", (Func<Linha, object>)(x => x.N));
                }
                else
                {
                    b.OpenComponent<Radzen.Blazor.RadzenDataGridColumn<Linha>>(3);
                    b.AddAttribute(4, "UniqueID", "N" + i);
                    b.AddAttribute(5, "Property", "N");
                }
                b.AddAttribute(6, "Width", "100px");
                b.AddAttribute(7, "Title", "N" + i);
                b.CloseComponent();
            }
        };
        for (int i = 0; i < 9; i++)
        {
            await using var ctx = new BunitContext();
            ctx.JSInterop.Mode = JSRuntimeMode.Loose;
            ctx.Services.AddOmniComponents();
            var start = GC.GetTotalAllocatedBytes(true);
            var tick = Stopwatch.GetTimestamp();
            IRenderedComponent<IComponent> grid = omni
                ? ctx.Render<OmniDataGrid<Linha>>(p => p.Add(g => g.Data, data).Add(g => g.AllowPaging, false)
                    .Add(g => g.VirtualizeColumns, window).Add(g => g.Columns, columns))
                : ctx.Render<Radzen.Blazor.RadzenDataGrid<Linha>>(p => p.Add(g => g.Data, data).Add(g => g.AllowPaging, false)
                    .Add(g => g.AllowColumnVirtualization, window).Add(g => g.Responsive, false).Add(g => g.Columns, columns));
            var ms = Stopwatch.GetElapsedTime(tick).TotalMilliseconds;
            var bytes = GC.GetTotalAllocatedBytes(true) - start;
            cells = grid.FindAll("tbody tr:first-child td").Count(td => td.TextContent.Trim() == "1");
            if (cells == 0 || grid.FindAll("tbody tr").Count != count) throw new InvalidDataException("Unexpected data.");
            if (i < 2) continue;
            times.Add(ms);
            allocations.Add(bytes);
        }
        Console.WriteLine($"{(omni ? "Omni" : "Radzen")},{count},{size},{window},{cells},{times.Order().ElementAt(3):F2},{allocations.Order().ElementAt(3)}");
    }
}

public sealed record Linha(int N);
