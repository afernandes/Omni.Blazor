namespace Omni.Blazor.Spreadsheet;

public sealed class Workbook
{
    private readonly List<Worksheet> _sheets = [];
    public IReadOnlyList<Worksheet> Sheets => _sheets.AsReadOnly();

    public Worksheet Add(string name, int rows = 1000, int columns = 100)
    {
        if (_sheets.Count >= 64 || name.Length > 31 ||
            _sheets.Any(s => string.Equals(name, s.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException(nameof(name));
        var sheet = new Worksheet(name, rows, columns);
        _sheets.Add(sheet);
        return sheet;
    }
}
