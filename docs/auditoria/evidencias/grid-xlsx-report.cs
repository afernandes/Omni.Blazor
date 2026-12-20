#:sdk Microsoft.NET.Sdk.Web
#:property ManagePackageVersionsCentrally=false
#:package DocumentFormat.OpenXml@3.5.1
#:package bunit@2.15.2
#:project ../../../src/Omni.Blazor.Spreadsheet/Omni.Blazor.Spreadsheet.csproj

using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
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
        b.AddAttribute(2, "Property", (Func<int, object>)(n => offset == 0 ? n % 3 : n * 10 + offset));
        b.CloseComponent();
    }
};
var grid = ctx.Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, columns)
    .Add(g => g.Data, Enumerable.Range(0, 9999).ToArray()).Add(g => g.AllowPaging, true));
using var stream = new MemoryStream();
var report = new GridXlsxOptions { GroupColumn = 0, SumColumns = [9] };
await grid.InvokeAsync(() => grid.Instance.ExportFormattedXlsxAsync(stream, report));
stream.Position = 0;
using var workbook = SpreadsheetDocument.Open(stream, false);
var validator = new OpenXmlValidator(DocumentFormat.OpenXml.FileFormatVersions.Office2019);
var errors = validator.Validate(workbook).Take(5).ToArray();
foreach (var error in errors) Console.WriteLine(error.Description);
var sheet = workbook.WorkbookPart!.WorksheetParts.Single().Worksheet!;
var cells = sheet.Descendants<DocumentFormat.OpenXml.Spreadsheet.Cell>().ToArray();
Console.WriteLine($"errors={errors.Length} cells={cells.Length} last={cells.Last().InnerText}");
if (errors.Length > 0 || cells.Length != 100008 || cells[^1].InnerText != "499940001")
    throw new InvalidDataException("Invalid report structure or sum.");
