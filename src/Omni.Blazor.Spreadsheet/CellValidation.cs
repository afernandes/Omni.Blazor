using System.Globalization;

namespace Omni.Blazor.Spreadsheet;

/// <summary>Validate raw input. Numeric literals use invariant notation and dates use ISO yyyy-MM-dd.</summary>
public sealed class CellValidation
{
    private readonly Func<string, bool> _accept;
    private readonly string _message;
    private readonly bool _allowBlank;

    private CellValidation(Func<string, bool> accept, string message, bool allowBlank)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        _accept = accept;
        _message = message;
        _allowBlank = allowBlank;
    }

    public string? Validate(string text) =>
        (text.Length == 0 ? _allowBlank : _accept(text)) ? null : _message;

    public static CellValidation List(IEnumerable<string> options, string message, bool allowBlank = true)
    {
        var choices = options.Take(10001).ToArray();
        if (choices.Length is 0 or > 10000) throw new ArgumentOutOfRangeException(nameof(options));
        return new(choices.ToHashSet(StringComparer.OrdinalIgnoreCase).Contains, message, allowBlank);
    }

    public static CellValidation Number(decimal minimum, decimal maximum, string message, bool allowBlank = true)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximum, minimum);
        return new(text => decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var value) && value >= minimum && value <= maximum, message, allowBlank);
    }

    public static CellValidation Date(DateOnly minimum, DateOnly maximum, string message, bool allowBlank = true)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maximum, minimum);
        return new(text => DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var value) && value >= minimum && value <= maximum, message, allowBlank);
    }
}
