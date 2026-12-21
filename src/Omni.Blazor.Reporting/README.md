# AndersonN.Omni.Blazor.Reporting

Optional extension for Omni.Blazor on .NET 10. Use matching package versions.
Configure `AddOmniComponents()` and include `OmniTheme` in your application.

Import `Omni.Blazor.Reporting` to export an OmniDataGrid to a writable stream.
Use the component reference after rendering and supply a cancellation token for long exports.

```csharp
await grid.ExportPdfAsync(destination, new GridPdfOptions("Inventory"), cancellationToken);
```

The caller owns the stream. Wide tables repeat the grouping column or first column
on subsequent panels. The default font supports Windows-1252. For additional characters,
supply a trusted monospace TrueType font licensed for embedding via TrueTypeFont.
The complete font is embedded and complex text shaping is unsupported.
