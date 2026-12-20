using System.Globalization;
using Omni.Blazor.Components;

namespace Omni.Blazor.Spreadsheet;

public static class GridWorkbookExtensions
{
    /// <summary>Write visible columns and the filtered result to XLSX. Strings are always literal, including numeric identifiers and formula-like input.</summary>
    public static async Task ExportXlsxAsync<TItem>(this OmniDataGrid<TItem> grid, Stream destination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        var table = await grid.GetExportTableAsync(cancellationToken: cancellationToken);
        if (table[0].Length > 16_384) throw new InvalidOperationException("Too many XLSX columns.");
        WorkbookExchange.WriteSheets([("Data", ReadCells())], destination);

        IEnumerable<(CellAddress, object?)> ReadCells()
        {
            for (var row = 0; row < table.Count; row++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                for (var column = 0; column < table[row].Length; column++)
                {
                    object? value = table[row][column];
                    if (value is byte or sbyte or short or ushort or int or uint or long or ulong)
                        value = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                    if (value is float or double)
                        value = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                    yield return (new CellAddress(row, column), value);
                }
            }
        }
    }
}
