namespace Omni.Blazor.Spreadsheet;

public sealed partial class Worksheet
{
    /// <summary>Snapshot of physical row indexes. Filter displayed text and sort typed values, keeping ties stable and blanks last.</summary>
    public IReadOnlyList<int> ViewRows(SheetRegion region, int column, string? contains = null, bool descending = false)
    {
        CheckRegion(region);
        if (column < region.Start.Column || column > region.End.Column) throw new ArgumentOutOfRangeException(nameof(column));
        int count = region.End.Row - region.Start.Row + 1;
        if (count > MaxStoredCells) throw new ArgumentOutOfRangeException(nameof(region));
        var rows = Enumerable.Range(region.Start.Row, count)
            .Where(row => string.IsNullOrEmpty(contains) ||
                Display(new(row, column)).Contains(contains, StringComparison.CurrentCultureIgnoreCase))
            .Select(row => (Row: row, Key: Value(new(row, column))));
        var comparer = Comparer<object>.Create((left, right) =>
            descending ? Compare(right, left) : Compare(left, right));
        return rows.OrderBy(item => item.Key is "").ThenBy(item => item.Key, comparer)
            .Select(item => item.Row).ToArray();
    }

    private static int Compare(object left, object right)
    {
        static int Rank(object value) => value switch { decimal => 0, DateOnly => 1, bool => 2, _ => 3 };
        int type = Rank(left).CompareTo(Rank(right));
        if (type != 0) return type;
        return (left, right) switch
        {
            (decimal a, decimal b) => a.CompareTo(b),
            (DateOnly a, DateOnly b) => a.CompareTo(b),
            (bool a, bool b) => a.CompareTo(b),
            _ => StringComparer.CurrentCultureIgnoreCase.Compare(left.ToString(), right.ToString())
        };
    }
}
