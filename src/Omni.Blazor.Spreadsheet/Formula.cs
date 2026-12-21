using System.Globalization;

namespace Omni.Blazor.Spreadsheet;

// A small expression grammar with a fixed function set. No script execution, reflection or external links.
internal sealed class Formula(string input, Func<string?, CellAddress, object> read, Action consume)
{
    private bool _checking;
    private int _index = 1;

    // Parse all branches without reading any cell. Only local, supported functions may
    // cross the workbook boundary, including those in unselected IF branches.
    internal static bool CanExchange(string raw)
    {
        if (raw.Length is < 2 or > 4096 || raw[0] != '=') return false;
        var parser = new Formula(raw, (_, _) => throw new FormatException(), () => { }) { _checking = true };
        try
        {
            parser.Expression(evaluate: false);
            parser.Skip();
            return parser._index == raw.Length;
        }
        catch (FormatException) { return false; }
    }

    private int _depth;
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public object Calculate()
    {
        var result = Expression();
        Skip();
        if (_index != input.Length || result is object[,]) throw new FormatException();
        return result;
    }

    private void Skip()
    {
        while (_index < input.Length && char.IsWhiteSpace(input[_index])) _index++;
    }

    private bool Take(string token)
    {
        Skip();
        if (!input.AsSpan(_index).StartsWith(token, StringComparison.Ordinal)) return false;
        _index += token.Length;
        return true;
    }

    private object Expression(int precedence = 0, bool evaluate = true)
    {
        consume();
        if (++_depth > 40) throw new FormatException();
        object value = Atom(evaluate);
        while (true)
        {
            Skip();
            if (_index == input.Length) break;
            var op = input[_index];
            int rank = op switch { '<' or '>' or '=' => 1, '+' or '-' => 2, '*' or '/' => 3, _ => 0 };
            if (rank <= precedence) break;
            _index++;
            var equal = (op == '<' || op == '>') && Take("=");
            var different = op == '<' && !equal && Take(">");
            var right = Expression(rank, evaluate);
            if (!evaluate) continue;
            value = op switch
            {
                '+' => Number(value) + Number(right),
                '-' => Number(value) - Number(right),
                '*' => Number(value) * Number(right),
                '/' => Number(value) / Number(right),
                '=' => Same(value, right),
                '<' when different => !Same(value, right),
                '<' => equal ? Number(value) <= Number(right) : Number(value) < Number(right),
                _ => equal ? Number(value) >= Number(right) : Number(value) > Number(right)
            };
        }
        _depth--;
        return value;
    }

    private object Atom(bool evaluate)
    {
        var negative = Take("-");
        if (negative || Take("+"))
        {
            var operand = Expression(3, evaluate);
            if (!evaluate) return 0m;
            return negative ? -Number(operand) : Number(operand);
        }
        if (Take("#REF!"))
        {
            if (evaluate) throw new InvalidOperationException("#REF!");
            return 0m;
        }
        if (Take("("))
        {
            var value = Expression(evaluate: evaluate);
            if (!Take(")")) throw new FormatException();
            return value;
        }
        if (Take("\""))
        {
            var text = new System.Text.StringBuilder();
            while (_index < input.Length)
            {
                char ch = input[_index++];
                if (ch == '"')
                {
                    if (_index == input.Length || input[_index] != '"') return text.ToString();
                    _index++;
                }
                text.Append(ch);
            }
            throw new FormatException();
        }
        bool quoted = Take("'");
        var token = quoted ? SheetName() : Word();
        string? sheet = null;
        if (Take("!"))
        {
            if (_checking && (token.Length is 0 or > 31 || token.IndexOfAny(['[', ']', ':', '/', '\\', '*', '?', '|']) >= 0))
                throw new FormatException();
            sheet = token;
            token = Word();
        }
        else if (quoted) throw new FormatException();
        if (sheet is null)
        {
            if (decimal.TryParse(token, NumberStyles.AllowDecimalPoint, Culture, out var n)) return n;
            if (bool.TryParse(token, out bool flag)) return flag;
            if (Take("("))
            {
                if (_checking && token.ToUpperInvariant() is not ("SUM" or "MIN" or "MAX" or "AVERAGE" or
                    "COUNT" or "COUNTA" or "COUNTBLANK" or "SUMIF" or "COUNTIF" or "IF" or "IFERROR" or
                    "AND" or "OR" or "NOT" or "VLOOKUP" or "XLOOKUP" or "DATE" or "YEAR" or "MONTH" or
                    "DAY" or "INT" or "ABS" or "SIGN" or "PRODUCT" or "ROUND" or "MOD" or "LEN" or
                    "LEFT" or "RIGHT" or "TRIM" or "LOWER" or "UPPER" or "CONCAT")) throw new FormatException();
                if (token.Equals("IFERROR", StringComparison.OrdinalIgnoreCase))
                    return IfError(evaluate);

                // Parse both branches under the same depth and work limits. Only the
                // selected branch may read cells, create dependencies or perform arithmetic.
                if (token.Equals("IF", StringComparison.OrdinalIgnoreCase))
                {
                    var condition = Expression(evaluate: evaluate);
                    var selected = evaluate && Convert.ToBoolean(condition, Culture);
                    if (!Take(",")) throw new FormatException();
                    var whenTrue = Expression(evaluate: selected);
                    if (!Take(",")) throw new FormatException();
                    var whenFalse = Expression(evaluate: evaluate && !selected);
                    if (!Take(")")) throw new FormatException();
                    return selected ? whenTrue : whenFalse;
                }

                List<object> args = [];
                do { args.Add(Expression(evaluate: evaluate)); } while (Take(","));
                if (!Take(")")) throw new FormatException();
                return evaluate ? Apply(token.ToUpperInvariant(), args) : 0m;
            }
        }
        var start = CellAddress.Parse(token);
        if (!Take(":")) return evaluate ? read(sheet, start) : 0m;
        var endCell = CellAddress.Parse(Word());
        int rows = endCell.Row - start.Row + 1;
        int cols = endCell.Column - start.Column + 1;
        if (rows < 1 || cols < 1 || (long)rows * cols > 10000) throw new FormatException();
        if (!evaluate) return 0m;
        var values = new object[rows, cols];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                values[r, c] = read(sheet, new(start.Row + r, start.Column + c));
        return values;
    }

    private object IfError(bool evaluate)
    {
        int start = _index;
        int depth = _depth;
        object value;
        bool failed = false;
        try
        {
            value = Expression(evaluate: evaluate);
        }
        catch (Exception ex) when (evaluate && (ex is ArithmeticException or FormatException or InvalidCastException ||
            ex is InvalidOperationException { Message: "#REF!" or "#N/A" }))
        {
            // Consume the failed branch without reads. Malformed syntax still fails the whole formula.
            _index = start;
            _depth = depth;
            value = Expression(evaluate: false);
            failed = true;
        }
        if (!Take(",")) throw new FormatException();
        var alternative = Expression(evaluate: failed);
        if (!Take(")")) throw new FormatException();
        return failed ? alternative : value;
    }

    private string SheetName()
    {
        var name = new System.Text.StringBuilder();
        while (_index < input.Length)
        {
            char ch = input[_index++];
            if (ch == '\'')
            {
                if (_index == input.Length || input[_index] != '\'') return name.ToString();
                _index++;
            }
            name.Append(ch);
        }
        throw new FormatException();
    }

    private string Word()
    {
        Skip();
        int start = _index;
        while (_index < input.Length && (char.IsLetterOrDigit(input[_index]) || input[_index] is '$' or '.' or '_')) _index++;
        if (start == _index) throw new FormatException();
        return input[start.._index];
    }

    private static string Text(object value) => Convert.ToString(value, Culture) ?? "";
    private static bool Same(object a, object b) => string.Equals(Text(a), Text(b), StringComparison.OrdinalIgnoreCase);
    private static decimal Number(object value) => value is "" ? 0m : Convert.ToDecimal(value, Culture);

    private static object Apply(string name, List<object> a)
    {
        object Arg(int i) => i < a.Count ? a[i] : throw new FormatException();
        int Integer(int i) => decimal.ToInt32(Number(Arg(i)));
        IEnumerable<object> Flatten(object value) => value is object[,] grid ? grid.Cast<object>() : [value];
        var values = a.SelectMany(Flatten);
        var numbers = values.OfType<decimal>();
        var first = a[0];
        if (name is "SUMIF" or "COUNTIF" or "XLOOKUP")
        {
            var column = Flatten(Arg(name == "XLOOKUP" ? 1 : 0)).ToArray();
            var compared = Arg(name == "XLOOKUP" ? 0 : 1);
            var match = Enumerable.Range(0, column.Length).Where(i => Same(column[i], compared));
            if (name == "COUNTIF") return (decimal)match.Count();
            var result = a.Count > 2 ? Flatten(a[2]).ToArray() : column;
            if (result.Length != column.Length) throw new FormatException();
            if (name == "SUMIF") return match.Sum(i => Number(result[i]));
            foreach (var i in match) return result[i];
            return a.Count > 3 ? Arg(3) : throw new InvalidOperationException("#N/A");
        }
        if (name == "VLOOKUP" && Arg(1) is object[,] table)
        {
            int col = Integer(2) - 1;
            if (col < 0 || col >= table.GetLength(1)) throw new FormatException();
            for (int r = 0; r < table.GetLength(0); r++)
                if (Same(table[r, 0], first)) return table[r, col];
            throw new InvalidOperationException("#N/A");
        }
        return name switch
        {
            "COUNTA" => (decimal)values.Count(v => v is not ""),
            "COUNTBLANK" when a.Count == 1 => (decimal)values.Count(v => v is ""),
            "PRODUCT" => numbers.DefaultIfEmpty(0m).Aggregate(1m, (product, number) => product * number),
            "INT" when a.Count == 1 => decimal.Floor(Number(first)),
            "SIGN" when a.Count == 1 => (decimal)Math.Sign(Number(first)),
            "LOWER" when a.Count == 1 => Text(first).ToLowerInvariant(),
            "UPPER" when a.Count == 1 => Text(first).ToUpperInvariant(),
            "TRIM" when a.Count == 1 => string.Join(" ", Text(first).Split(' ', StringSplitOptions.RemoveEmptyEntries)),
            "SUM" => numbers.Sum(),
            "COUNT" => (decimal)numbers.Count(),
            "AVERAGE" => numbers.Any() ? numbers.Average() : throw new DivideByZeroException(),
            "MIN" => numbers.Min(),
            "MAX" => numbers.Max(),
            "ABS" => Math.Abs(Number(first)),
            "ROUND" => decimal.Round(Number(first), Integer(1), MidpointRounding.ToEven),
            "MOD" => Number(first) - Number(Arg(1)) * decimal.Floor(Number(first) / Number(Arg(1))),
            "AND" => values.All(v => Convert.ToBoolean(v, Culture)),
            "OR" => values.Any(v => Convert.ToBoolean(v, Culture)),
            "NOT" => !Convert.ToBoolean(first, Culture),
            "LEN" => (decimal)Text(first).Length,
            "LEFT" => Text(first)[..Math.Min(Text(first).Length, Integer(1))],
            "RIGHT" => Text(first)[^Math.Min(Text(first).Length, Integer(1))..],
            "CONCAT" => Join(values),
            "DATE" => new DateOnly(Integer(0), Integer(1), Integer(2)),
            "YEAR" when first is DateOnly d => (decimal)d.Year,
            "MONTH" when first is DateOnly d => (decimal)d.Month,
            "DAY" when first is DateOnly d => (decimal)d.Day,
            _ => throw new FormatException()
        };
    }

    private static string Join(IEnumerable<object> values)
    {
        var text = new System.Text.StringBuilder();
        foreach (var value in values)
        {
            var part = Text(value);
            if (text.Length + part.Length > 4096) throw new FormatException();
            text.Append(part);
        }
        return text.ToString();
    }
}
