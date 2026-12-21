# AndersonN.Omni.Blazor.Spreadsheet

Optional extension for Omni.Blazor on .NET 10. Use matching package versions.
Configure `AddOmniComponents()` and include `OmniTheme` in your application.

Create a workbook once per editing session and keep it in the owning component.
Import `Omni.Blazor.Spreadsheet` for the workbook and `Omni.Blazor.Components` for the control.

```csharp
private readonly Workbook budget = new();

protected override void OnInitialized()
{
    budget.Add("Forecast", rows: 100, columns: 12);
}
```

```razor
<OmniSpreadsheet Book="@budget" Height="480px" FrozenColumns="1" />
```

Use the formula bar to edit a cell and press Enter to apply. Keep FrozenRows at zero
for row virtualization. Handle Changed to persist edits in your application.

## Editing and rules

Set `ReadOnly` to block changes through this control. Code owning the workbook
can still edit it. Toggle `ShowToolbar` and `ShowFormulaBar` independently.
Enable `AllowResizing` for per-column sizing and uniform row height. Fit estimates
the content size from populated cells, with a maximum of 720 px per column and
240 px per row.

```csharp
var sheet = budget.Sheets[0];
sheet.ProtectRow(0);
SheetRegion quantities = new(new(1, 1), new(99, 1));
sheet.SetValidation(quantities, CellValidation.Number(0, 1000, "Enter 0 to 1000"));
sheet.SetConditionalClass(quantities,
    (_, value) => value is decimal n && n == 0 ? "out-of-stock" : null);
```

Define the CSS class in your application. Regions use inclusive, zero-based
coordinates. All overlapping restrictions apply. Validation runs on raw input
before the batch is committed, using invariant decimals and ISO dates.
Changing restrictions clears history. The last ten edits include cell contents,
formats, horizontal merges and dimensions. A cross-sheet cut validates both sides
before writing. Undo is available when that operation is the most recent change on
both sheets. Internal copies translate relative references and remain available
within the same workbook. Browser clipboard shortcuts exchange plain text.

## References, capacity and views

```csharp
var summary = budget.Add("Summary");
summary.Set("A1", "=SUM(Forecast!B2:B100)");
var rows = budget.Sheets[0].ViewRows(quantities, column: 1, descending: true);
```

Quote sheet names containing spaces as in `='Unit prices'!B2`. Escape apostrophes
by doubling them. Both endpoints of a range belong to the sheet named before
the first address. An unqualified reference uses the sheet holding the formula.

Each sheet supports 100,000 populated cells and 8,388,608 UTF-16 code units
of raw input. Each batch or rectangular transfer is limited to 10,000 cells.
Empty input frees the address. Range formulas evaluate up to 10,000 cells.

Set `AllowRangeView` to enable the interval controls. Select the sort/filter
column and enter an inclusive address range such as `A2:D5`. The result is a
snapshot of physical row indexes. Apply again to update the order after editing.
Clear the view before multi-row fills or internal rectangle transfers. Home and
End move within the row. Ctrl or Command moves to sheet corners with those
keys. Page Up and Page Down move by viewport. Shift extends the selection.

## XLSX

The default exchange uses calculated values. To exchange supported formulas
explicitly, use both overloads with `preserveFormulas: true`.

```csharp
WorkbookExchange.WriteXlsx(budget, output, preserveFormulas: true);
var restored = WorkbookExchange.ReadXlsx(input, preserveFormulas: true);
```

Unsupported functions, links to other files and shared or array formulas fall back
to cached values. The local evaluator supports a limited subset of Excel formulas.
Supported populated-cell formats include G, N0, N2, P0, P2, F2, C2 and D.
Dates use ISO input. Whole-day serials in built-in format 14 respect the workbook
epoch. The fictitious 1900-02-29 remains numeric. Widths are approximate across
fonts. Custom format codes, application rules, CSS and vertical merges are not
restored. Inputs are limited to 16 MiB compressed and uncompressed.
