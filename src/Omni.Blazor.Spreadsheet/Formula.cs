using System.Globalization;

namespace Omni.Blazor.Spreadsheet;

// A small expression grammar with a fixed function set. No script execution, reflection or external links.
internal sealed class Formula(string input, Func<CellAddress, object> read, Action consume)
{
    private int _index = 1;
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

    private object Expression(int precedence = 0)
    {
        consume();
        if (++_depth > 40) throw new FormatException();
        object value = Atom();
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
            var right = Expression(rank);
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

    private object Atom()
    {
        if (Take("-")) return -Number(Expression(3));
        if (Take("+")) return Number(Expression(3));
        if (Take("("))
        {
            var value = Expression();
            if (!Take(")")) throw new FormatException();
            return value;
        }
        if (Take("\""))
        {
            int end = input.IndexOf('"', _index);
            if (end < 0) throw new FormatException();
            string text = input[_index..end];
            _index = end + 1;
            return text;
        }
        var token = Word();
        if (decimal.TryParse(token, NumberStyles.AllowDecimalPoint, Culture, out var n)) return n;
        if (bool.TryParse(token, out bool flag)) return flag;
        if (Take("("))
        {
            List<object> args = [];
            do { args.Add(Expression()); } while (Take(","));
            if (!Take(")")) throw new FormatException();
            return Apply(token.ToUpperInvariant(), args);
        }
        var start = CellAddress.Parse(token);
        if (!Take(":")) return read(start);
        var endCell = CellAddress.Parse(Word());
        int rows = endCell.Row - start.Row + 1;
        int cols = endCell.Column - start.Column + 1;
        if (rows < 1 || cols < 1 || (long)rows * cols > 10000) throw new FormatException();
        var values = new object[rows, cols];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                values[r, c] = read(new(start.Row + r, start.Column + c));
        return values;
    }

    private string Word()
    {
        Skip();
        int start = _index;
        while (_index < input.Length && (char.IsAsciiLetterOrDigit(input[_index]) || input[_index] is '$' or '.')) _index++;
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
            return Arg(3);
        }
        if (name == "VLOOKUP" && Arg(1) is object[,] table)
        {
            int col = Integer(2) - 1;
            if (col < 0 || col >= table.GetLength(1)) throw new FormatException();
            for (int r = 0; r < table.GetLength(0); r++)
                if (Same(table[r, 0], first)) return table[r, col];
            throw new FormatException();
        }
        return name switch
        {
            "SUM" => numbers.Sum(),
            "COUNT" => (decimal)numbers.Count(),
            "AVERAGE" => numbers.Average(),
            "MIN" => numbers.Min(),
            "MAX" => numbers.Max(),
            "ABS" => Math.Abs(Number(first)),
            "ROUND" => decimal.Round(Number(first), Integer(1), MidpointRounding.ToEven),
            "MOD" => Number(first) - Number(Arg(1)) * decimal.Floor(Number(first) / Number(Arg(1))),
            "IF" => Convert.ToBoolean(first, Culture) ? Arg(1) : Arg(2),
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
