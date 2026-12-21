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
