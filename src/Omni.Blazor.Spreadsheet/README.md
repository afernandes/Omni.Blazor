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
Changing restrictions clears value history. The internal toolbar copies formulas
with adjusted references and defers clearing a cut until paste succeeds. Switching
sheets clears the internal clipboard. Browser clipboard shortcuts exchange plain text.

XLSX exchange uses calculated values. It preserves supported built-in number
formats on populated cells, horizontal merges, sheet dimensions, individual column
widths and uniform row height. External formulas, application rules and CSS are
not restored. Column widths are approximate across fonts.
