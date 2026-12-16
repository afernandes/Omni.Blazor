namespace Omni.Blazor.Models;

/// <summary>Independent color seeds for status messages.</summary>
public sealed record ThemeSignals
{
    public string Success { get; }
    public string Info { get; }
    public string Warning { get; }
    public string Error { get; }

    public static ThemeSignals Default { get; } = new("#047857", "#1d4ed8", "#92400e", "#b91c1c");

    public ThemeSignals(string success, string info, string warning, string error)
    {
        Success = Validate(success);
        Info = Validate(info);
        Warning = Validate(warning);
        Error = Validate(error);
    }

    private static string Validate(string value) =>
        value is { Length: 7 } && value[0] == '#' && value.Skip(1).All(char.IsAsciiHexDigit)
            ? value : throw new ArgumentException("Expected an RGB color in #RRGGBB format.", nameof(value));
}
