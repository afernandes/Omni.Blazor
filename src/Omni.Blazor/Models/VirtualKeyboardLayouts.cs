namespace Omni.Blazor.Models;

/// <summary>
/// The layouts behind <see cref="VirtualKeyboardType"/>. They are ordinary
/// <see cref="VirtualKeyboardLayout"/> values, so a consumer can start from one and
/// adjust it rather than describing a whole keyboard from scratch.
/// </summary>
public static class VirtualKeyboardLayouts
{
    /// <summary>Returns the built-in layout for <paramref name="type"/>.</summary>
    public static VirtualKeyboardLayout For(VirtualKeyboardType type) => type switch
    {
        VirtualKeyboardType.Numeric => Numeric(),
        VirtualKeyboardType.Email => Email(),
        VirtualKeyboardType.Decimal => DecimalPad(),
        VirtualKeyboardType.Qwertz => Qwertz(),
        VirtualKeyboardType.Azerty => Azerty(),
        VirtualKeyboardType.Combined => Combined(),
        VirtualKeyboardType.Barcode => Barcode(),
        VirtualKeyboardType.Quantity => Quantity(),
        _ => Standard()
    };

    /// <summary>Full QWERTY with a digit row, Shift, Symbols and a space bar.</summary>
    public static VirtualKeyboardLayout Standard() => new()
    {
        Name = "Standard",
        Rows =
        [
            Row("1", "2", "3", "4", "5", "6", "7", "8", "9", "0"),
            Row("q", "w", "e", "r", "t", "y", "u", "i", "o", "p"),
            Row("a", "s", "d", "f", "g", "h", "j", "k", "l", "ç"),
            new VirtualKeyboardRow
            {
                Keys =
                [
                    new() { Kind = VirtualKeyboardKeyKind.Shift, Label = "⇧", Width = 1.5 },
                    Char("z"), Char("x"), Char("c"), Char("v"),
                    Char("b"), Char("n"), Char("m"),
                    new() { Kind = VirtualKeyboardKeyKind.Backspace, Label = "⌫", Width = 1.5 }
                ]
            },
            new VirtualKeyboardRow
            {
                Keys =
                [
                    new() { Kind = VirtualKeyboardKeyKind.Symbols, Label = "?!#", Width = 1.5 },
                    new() { Kind = VirtualKeyboardKeyKind.Space, Width = 4.5 },
                    Char("-"), Char(","), Char("."), Char(";")
                ]
            }
        ],
        ShiftMap = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["1"] = "!",
            ["2"] = "@",
            ["3"] = "#",
            ["4"] = "$",
            ["5"] = "%",
            ["6"] = "?",
            ["7"] = "&",
            ["8"] = "*",
            ["9"] = "(",
            ["0"] = ")"
        },
        SymbolsMap = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["1"] = "!",
            ["2"] = "@",
            ["3"] = "#",
            ["4"] = "$",
            ["5"] = "%",
            ["6"] = "?",
            ["7"] = "&",
            ["8"] = "*",
            ["9"] = "(",
            ["0"] = ")",
            ["-"] = "_",
            [","] = "<",
            ["."] = ">",
            [";"] = ":"
        }
    };

    /// <summary>Telephone-style digit pad. The bottom-left slot is blank, to align 0 under 8.</summary>
    public static VirtualKeyboardLayout Numeric() => new()
    {
        Name = "Numeric",
        Rows =
        [
            Row("1", "2", "3"),
            Row("4", "5", "6"),
            Row("7", "8", "9"),
            new VirtualKeyboardRow
            {
                Keys =
                [
                    new() { Kind = VirtualKeyboardKeyKind.Blank },
                    Char("0"),
                    new() { Kind = VirtualKeyboardKeyKind.Backspace, Label = "⌫" }
                ]
            }
        ]
    };

    /// <summary>QWERTY without digits, with the keys an address actually needs.</summary>
    public static VirtualKeyboardLayout Email() => new()
    {
        Name = "Email",
        Rows =
        [
            Row("q", "w", "e", "r", "t", "y", "u", "i", "o", "p"),
            Row("a", "s", "d", "f", "g", "h", "j", "k", "l", "_"),
            new VirtualKeyboardRow
            {
                Keys =
                [
                    Char("z"), Char("x"), Char("c"), Char("v"), Char("b"),
                    Char("n"), Char("m"), Char("-"), Char("."),
                    new() { Kind = VirtualKeyboardKeyKind.Backspace, Label = "⌫", Width = 1.5 }
                ]
            },
            new VirtualKeyboardRow
            {
                Keys =
                [
                    new() { Kind = VirtualKeyboardKeyKind.Shift, Label = "⇧", Width = 1.5 },
                    Char("@"),
                    new() { Text = ".com", Label = ".com", Width = 2 },
                    new() { Kind = VirtualKeyboardKeyKind.Space, Width = 3 },
                    new() { Kind = VirtualKeyboardKeyKind.Clear, Label = "⌧", Width = 1.5 }
                ]
            }
        ]
    };

    /// <summary>Decimal pad using the requested separator or the current culture.</summary>
    public static VirtualKeyboardLayout DecimalPad(string? separator = null) => new()
    {
        Name = "Decimal",
        Rows =
        [
            Row("1", "2", "3"),
            Row("4", "5", "6"),
            Row("7", "8", "9"),
            new VirtualKeyboardRow
            {
                Keys =
                [
                    Char(separator ?? System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator),
                    Char("0"),
                    new() { Kind = VirtualKeyboardKeyKind.Backspace }
                ]
            }
        ]
    };

    /// <summary>Code entry with leading zeros preserved as text.</summary>
    public static VirtualKeyboardLayout Barcode() => new()
    {
        Name = "Barcode",
        Rows =
        [
            Row("1", "2", "3"),
            Row("4", "5", "6"),
            Row("7", "8", "9"),
            Row("00", "0", "000"),
            new() { Keys = [new() { Kind = VirtualKeyboardKeyKind.Clear }, new() { Kind = VirtualKeyboardKeyKind.Backspace }] }
        ]
    };

    /// <summary>Entry pad for fractional quantities. The receiving field handles numeric validation.</summary>
    public static VirtualKeyboardLayout Quantity(string? separator = null) => new()
    {
        Name = "Quantity",
        Rows =
        [
            .. DecimalPad(separator).Rows,
            new() { Keys = [Char("00"), Char("000"), new() { Kind = VirtualKeyboardKeyKind.Clear }] }
        ]
    };

    /// <summary>QWERTZ letter arrangement with the standard symbol layer.</summary>
    public static VirtualKeyboardLayout Qwertz() => Alphabet("QWERTZ", "qwertzuiop", "asdfghjklö", "yxcvbnm");

    /// <summary>AZERTY letter arrangement with the standard symbol layer.</summary>
    public static VirtualKeyboardLayout Azerty() => Alphabet("AZERTY", "azertyuiop", "qsdfghjklm", "wxcvbn,");

    /// <summary>Standard keyboard and a decimal keypad sharing one binding.</summary>
    public static VirtualKeyboardLayout Combined(string? separator = null)
    {
        var standard = Standard();
        return new VirtualKeyboardLayout
        {
            Name = "Combined",
            HasNumberPad = true,
            Rows = [.. standard.Rows, .. DecimalPad(separator).Rows],
            ShiftMap = standard.ShiftMap,
            SymbolsMap = standard.SymbolsMap
        };
    }

    private static VirtualKeyboardLayout Alphabet(string name, string top, string middle, string bottom)
    {
        var standard = Standard();
        var modifiers = standard.Rows[3].Keys;
        return new VirtualKeyboardLayout
        {
            Name = name,
            Rows =
            [
                standard.Rows[0],
                Row(top.Select(ch => ch.ToString()).ToArray()),
                Row(middle.Select(ch => ch.ToString()).ToArray()),
                new VirtualKeyboardRow
                {
                    Keys = [modifiers[0], .. bottom.Select(ch => Char(ch.ToString())), modifiers[^1]]
                },
                standard.Rows[4]
            ],
            ShiftMap = standard.ShiftMap,
            SymbolsMap = standard.SymbolsMap
        };
    }

    private static VirtualKeyboardRow Row(params string[] characters) =>
        new() { Keys = [.. characters.Select(Char)] };

    private static VirtualKeyboardKey Char(string text) => new() { Text = text };
}
