#:sdk Microsoft.NET.Sdk.Web
#:package bunit@2.15.2
#:project ../../../src/Omni.Blazor/Omni.Blazor.csproj
#:package Radzen.Blazor@13.8.1

using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Omni.Blazor;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

await using var ctx = new BunitContext();
ctx.JSInterop.Mode = JSRuntimeMode.Loose;
ctx.Services.AddOmniComponents();
RenderFragment Col(ColumnFilterType type) => b =>
{
    b.OpenComponent<OmniDataGridColumn<int>>(0);
    b.AddAttribute(1, "Title", "N");
    b.AddAttribute(2, "PropertyName", "N");
    b.AddAttribute(3, "Property", (Func<int, object>)(x => x));
    b.AddAttribute(4, "Filterable", true);
    b.AddAttribute(5, "Groupable", true);
    b.AddAttribute(6, "FilterType", type);
    b.AddAttribute(7, "FilterOperators", new[] { FilterOperator.Equals });
    b.AddAttribute(8, "FilterSelectOptions", new object[] { 1, 10 });
    b.CloseComponent();
};
foreach (var type in Enum.GetValues<ColumnFilterType>())
{
    var grid = ctx.Render<OmniDataGrid<int>>(p => p.Add(c => c.Data, new[] { 1, 10, 21, 2 })
        .Add(c => c.AllowColumnFilter, true).Add(c => c.DebounceMs, 0).Add(c => c.Columns, Col(type)));
    if (type == ColumnFilterType.Number)
    {
        await grid.InvokeAsync(() => grid.FindComponent<OmniNumeric<decimal?>>().Instance.ValueChanged.InvokeAsync(1m));
        Console.WriteLine($"Number op={grid.Instance.CaptureViewState().Filters.Single().Operator} rows={string.Join(",", grid.FindAll("tbody tr").Select(r => r.TextContent.Trim()))}");
    }
}

// Return one synthetic group, deliberately different from the local grouping.
GridState<int>? last = null;
int calls = 0;
ValueTask<GridLoadResult<int>> Provider(GridState<int> q, CancellationToken token)
{
    calls++;
    last = q;
    return ValueTask.FromResult(new GridLoadResult<int>([1, 2], 100, [new GroupResult<int>("N", "SERVIDOR", [1, 2])]));
}
var g = ctx.Render<OmniDataGrid<int>>(p => p.Add(c => c.DataProvider, Provider)
    .Add(c => c.AllowGrouping, true).Add(c => c.PageSize, 2).Add(c => c.Columns, Col(ColumnFilterType.Number)));
await g.InvokeAsync(() => g.Instance.GroupByAsync("N"));
Console.WriteLine($"groups={g.Instance.CaptureViewState().Groups.Count} sent={last!.GroupBy.Count} rows={g.Instance.VisibleGroupRowCount} server={g.Markup.Contains("SERVIDOR")} requests={calls}");
await g.InvokeAsync(() => g.Render(p => p.Add(c => c.Class, "visual")));
Console.WriteLine($"requests after Class change={calls}");
ctx.JSInterop.SetupModule("_content/Radzen.Blazor/Radzen.Blazor.js");

// Count cells that display data, excluding spacers and row actions.
var sample = new[] { new Linha(1), new Linha(10), new Linha(21), new Linha(2) };
foreach (var pct in new[] { false, true })
{
    RenderFragment columns = b =>
    {
        for (int i = 0; i < 100; i++)
        {
            b.OpenComponent<OmniDataGridColumn<Linha>>(0);
            b.AddAttribute(1, "Title", "N" + i);
            b.AddAttribute(2, "PropertyName", "N" + i);
            b.AddAttribute(3, "Property", (Func<Linha, object>)(x => x.N));
            b.AddAttribute(4, "Width", pct && i == 0 ? "10%" : "100px");
            b.CloseComponent();
        }
    };
    var omni = ctx.Render<OmniDataGrid<Linha>>(p => p.Add(c => c.Data, sample).Add(c => c.EditMode, DataGridEditMode.Row)
        .Add(c => c.VirtualizeColumns, true).Add(c => c.Columns, columns));
    Console.WriteLine($"Omni pct={pct} td={omni.FindAll("tbody tr:first-child td").Count} values={omni.FindAll("tbody tr:first-child td").Count(td => td.TextContent.Trim() == "1")}");
    if (!pct)
    {
        await omni.Find(".omni-grid-edit-actions button").ClickAsync(new());
        Console.WriteLine($"Omni editing values={omni.FindAll("tbody tr:first-child td").Count(td => td.TextContent.Trim() == "1")}");
    }
    RenderFragment rzcols = b =>
    {
        for (int i = 0; i < 100; i++)
        {
            b.OpenComponent<Radzen.Blazor.RadzenDataGridColumn<Linha>>(0);
            b.AddAttribute(1, "Title", "N" + i);
            b.AddAttribute(2, "Property", "N");
            b.AddAttribute(3, "UniqueID", "N" + i);
            b.AddAttribute(4, "Width", pct && i == 0 ? "10%" : "100px");
            b.CloseComponent();
        }
    };
    var rad = ctx.Render<Radzen.Blazor.RadzenDataGrid<Linha>>(p => p.Add(c => c.Data, sample)
        .Add(c => c.AllowColumnVirtualization, true).Add(c => c.Responsive, false).Add(c => c.Columns, rzcols));
    Console.WriteLine($"Radzen pct={pct} td={rad.FindAll("tbody tr:first-child td").Count} values={rad.FindAll("tbody tr:first-child td").Count(td => td.TextContent.Trim() == "1")}");
    if (!pct)
    {
        await rad.InvokeAsync(() => rad.Instance.EditRow(sample[0]));
        Console.WriteLine($"Radzen editing values={rad.FindAll("tbody tr:first-child td").Count(td => td.TextContent.Trim() == "1")}");
    }
}
var rz = ctx.Render<Radzen.Blazor.RadzenDataGrid<Linha>>(p => p.Add(c => c.Data, sample).Add(c => c.AllowFiltering, true)
    .Add(c => c.FilterMode, Radzen.FilterMode.Simple).Add(c => c.Columns, b =>
    {
        b.OpenComponent<Radzen.Blazor.RadzenDataGridColumn<Linha>>(0);
        b.AddAttribute(1, "Property", "N");
        b.AddAttribute(2, "FilterValue", 1);
        b.AddAttribute(3, "FilterOperator", Radzen.FilterOperator.Equals);
        b.CloseComponent();
    }));
Console.WriteLine($"Radzen numeric={rz.FindAll("input[role=spinbutton]").Count} rows={string.Join(",", rz.FindAll("tbody tr").Select(r => r.TextContent.Trim()))}");

var before = calls;
for (int i = 0; i < 5; i++)
    g.Render(p => p.Add(c => c.Class, "visual" + i));
Console.WriteLine($"Omni 5 renders={calls - before}");
int rcalls = 0;
var rad2 = ctx.Render<Radzen.Blazor.RadzenDataGrid<Linha>>(p => p
    .Add(c => c.LoadData, (Radzen.LoadDataArgs _) => { rcalls++; })
    .Add(c => c.Count, 100).Add(c => c.Data, sample).Add(c => c.AllowPaging, true));
await rad2.InvokeAsync(() => rad2.Instance.Reload());
Console.WriteLine($"Radzen initial requests={rcalls}");
var baseCalls = rcalls;
for (int i = 0; i < 5; i++)
    rad2.Render(p => p.Add(c => c.Style, $"width:{100 + i}px"));
Console.WriteLine($"Radzen 5 renders={rcalls - baseCalls}");

var remote = ctx.Render<OmniDataGrid<int>>(p => p.Add(c => c.DataProvider, Provider).Add(c => c.AllowPaging, true)
    .Add(c => c.PageSize, 2).Add(c => c.Columns, Col(ColumnFilterType.Number)));
before = calls;
for (int i = 0; i < 5; i++)
    remote.Render(p => p.Add(c => c.Style, $"width:{100 + i}px"));
Console.WriteLine($"Omni 5 renders style={calls - before}");

// All selected keys are outside the requested window.
foreach (int size in new[] { 0, 100, 1000, 10000 })
{
    int keys = 0;
    object Key(int i) { keys++; return i; }
    ValueTask<GridLoadResult<int>> Window(GridState<int> q, CancellationToken token)
        => ValueTask.FromResult(new GridLoadResult<int>(Enumerable.Range(q.Skip, q.Top).ToArray(), 1000000));
    var v = ctx.Render<OmniDataGrid<int>>(p => p.Add(c => c.DataProvider, Window)
        .Add(c => c.Virtualize, true).Add(c => c.RemoteVirtualize, true)
        .Add(c => c.KeySelector, Key).Add(c => c.AllowMultiSelection, true)
        .Add(c => c.SelectedItems, Enumerable.Range(20000, size).ToHashSet())
        .Add(c => c.Columns, Col(ColumnFilterType.Number)));
    keys = 0;
    await v.Instance.GridRowsChanged(1, 1, 1000, 10, 44);
    Console.WriteLine($"selected={size} keys={keys} mounted={v.FindAll("tr[data-remote-index]").Count}");
}
public sealed record Linha(int N);
