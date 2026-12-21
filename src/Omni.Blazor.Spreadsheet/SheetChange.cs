namespace Omni.Blazor.Spreadsheet;

internal sealed class SheetChange(SheetHistory[] owners, Action exchange)
{
    internal SheetHistory[] Owners { get; } = owners;
    internal Action? Exchange { get; set; } = exchange;
}
