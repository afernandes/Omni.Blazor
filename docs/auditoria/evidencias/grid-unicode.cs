#:sdk Microsoft.NET.Sdk.Web
#:property ManagePackageVersionsCentrally=false
#:package bunit@2.15.2
#:project ../../../src/Omni.Blazor.Reporting/Omni.Blazor.Reporting.csproj

using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor;
using Omni.Blazor.Components;
using Omni.Blazor.Reporting;

await using var ctx = new BunitContext();
ctx.Services.AddOmniComponents();
ctx.JSInterop.Mode = JSRuntimeMode.Loose;
RenderFragment columns = b =>
{
    for (var column = 0; column < 15; column++)
    {
        var offset = column;
        b.OpenComponent<OmniDataGridColumn<int>>(0);
        b.SetKey(column);
        b.AddAttribute(1, "Title", $"C{column}");
        b.AddAttribute(2, "Property", (Func<int, object>)(n => offset == 0 ? "Δοκιμή" : n * 10 + offset));
        b.CloseComponent();
    }
};
var grid = ctx.Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 }).Add(g => g.Columns, columns));
var font = await File.ReadAllBytesAsync(args[0]);
await using var output = File.Create(args[1]);
await grid.InvokeAsync(() => grid.Instance.ExportPdfAsync(output, new GridPdfOptions("Vendas")
{
    GroupColumn = 0,
    SumColumns = [14],
    TrueTypeFont = font
}));
