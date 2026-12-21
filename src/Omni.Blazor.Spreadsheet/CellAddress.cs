using System.Globalization;
using System.Text.RegularExpressions;

namespace Omni.Blazor.Spreadsheet;

/// <summary>Zero-based coordinates with one-based A1 notation.</summary>
public readonly partial record struct CellAddress(int Row, int Column)
{
    [GeneratedRegex(@"(?<![A-Za-z0-9_])(\$?)([A-Za-z]{1,3})(\$?)([1-9]\d{0,6})(?![A-Za-z0-9_])")]
    internal static partial Regex Reference();

    public static CellAddress Parse(string address)
    {
        var m = Reference().Match(address);
        if (!m.Success || m.Length != address.Length) throw new FormatException(address);
        var column = 0;
        foreach (var c in m.Groups[2].Value.ToUpperInvariant()) column = column * 26 + c - 'A' + 1;
        return new(int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture) - 1, column - 1);
    }

    public static string Letter(int column)
    {
        if (column is < 0 or >= 16384) throw new ArgumentOutOfRangeException(nameof(column));
        string value = "";
        for (int i = column + 1; i > 0; i = (i - 1) / 26)
            value = (char)('A' + (i - 1) % 26) + value;
        return value;
    }

    public override string ToString() => Letter(Column) + (Row + 1).ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex("""'([^']|'')*'|"([^"]|"")*"|(?<![\p{L}0-9_])(\$?)([A-Za-z]{1,3})(\$?)([1-9]\d{0,6})(?![\p{L}0-9_]|\s*!)""", RegexOptions.ExplicitCapture)]
    private static partial Regex TranslationTokens();

    public static string Translate(string input, int rows, int columns)
    {
        if (!input.StartsWith('=')) return input;
        return TranslationTokens().Replace(input, match =>
        {
            if (match.Value[0] is '\'' or '"') return match.Value;
            var a = Parse(match.Value);
            var parts = Reference().Match(match.Value).Groups;
            var c = a.Column + (parts[1].Length == 0 ? columns : 0);
            var r = a.Row + (parts[3].Length == 0 ? rows : 0);
            if (r is < 0 or >= 1048576 || c is < 0 or >= 16384) return "#REF!";
            return parts[1].Value + Letter(c) + parts[3].Value + (r + 1).ToString(CultureInfo.InvariantCulture);
        });
    }
}
