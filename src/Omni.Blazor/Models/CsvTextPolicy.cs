namespace Omni.Blazor.Models;

/// <summary>Controls whether CSV text is safe to open in spreadsheet applications.</summary>
public enum CsvTextPolicy
{
    /// <summary>Prefix formula-like text with an apostrophe; numeric values retain their numeric representation.</summary>
    SpreadsheetSafe,
    /// <summary>Preserve exact source text. Use only for trusted machine-to-machine consumers.</summary>
    PreserveText
}
