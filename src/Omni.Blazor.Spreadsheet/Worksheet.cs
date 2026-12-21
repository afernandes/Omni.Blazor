using System.Globalization;

namespace Omni.Blazor.Spreadsheet;

/// <summary>A sparse worksheet. Values are invariant text, decimals or formulas. Own it on the UI dispatcher.</summary>
public sealed partial class Worksheet
{
    public const int MaxStoredCells = 100000;
    public const int MaxBatchCells = 10000;
    private const int MaxCharacters = 8 * 1024 * 1024;
    private readonly Dictionary<CellAddress, string> _cells = [];
    private readonly SheetHistory _history = new();
    private int _characters;
    private readonly Dictionary<CellAddress, object> _cache = [];
    private readonly Dictionary<CellAddress, HashSet<SheetCell>> _dependents = [];
    private readonly Dictionary<CellAddress, HashSet<SheetCell>> _sources = [];
    private int _edges;
    internal Workbook? Owner { get; init; }
    private readonly HashSet<CellAddress> _locked = [];
    private readonly Dictionary<CellAddress, string> _formats = [];
    private readonly Dictionary<CellAddress, int> _merges = [];
    public string Name { get; }
    public int Rows { get; }
    public int Columns { get; }
    public IEnumerable<CellAddress> Used => _cells.Keys;
    public bool CanUndo => _history.CanUndo;
    public bool CanRedo => _history.CanRedo;
    public Func<CellAddress, string, string?>? Validator
    {
        get;
        set
        {
            if (field != value) _history.ForgetHistory();
            field = value;
        }
    }
    public Func<CellAddress, object, string?>? ConditionalClass { get; set; }

    public Worksheet(string name, int rows = 1000, int columns = 100)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (rows is < 1 or > 1048576 || columns is < 1 or > 16384) throw new ArgumentOutOfRangeException(nameof(rows));
        Name = name;
        Rows = rows;
        Columns = columns;
    }

    public string Raw(CellAddress address) => _cells.GetValueOrDefault(address, "");
    public void Protect(CellAddress address, bool locked = true)
    {
        if (!Contains(address)) throw new ArgumentOutOfRangeException(nameof(address));
        if (locked ? _locked.Add(address) : _locked.Remove(address))
            _history.ForgetHistory();
    }

    public void Format(CellAddress address, string format)
    {
        if (format is not ("N2" or "C2" or "P2" or "G" or "N0" or "P0" or "F2" or "D")) throw new ArgumentException(nameof(format));
        if (!CanEdit(address)) throw new InvalidOperationException("#REF!");
        if (GetFormat(address) == format) return;
        _history.Record(() =>
        {
            string previous = GetFormat(address);
            if (format == "G") _formats.Remove(address);
            else _formats[address] = format;
            format = previous;
            Invalidate([address]);
        });
    }

    internal string GetFormat(CellAddress address) => _formats.GetValueOrDefault(address, "G");

    public bool HasMerges => _merges.Count != 0;
    public int Span(CellAddress address) => _merges.GetValueOrDefault(address, 1);

    public void Merge(CellAddress start, int width)
    {
        if (!Contains(start) || width < 1 || width > Columns - start.Column) throw new ArgumentOutOfRangeException(nameof(width));
        if (Span(start) > 1 && width == 1)
        {
            int old = Span(start);
            for (int i = 0; i < old; i++)
                if (IsLocked(new(start.Row, start.Column + i))) throw new InvalidOperationException("#REF!");
            RecordMerge(start, old, false);
            return;
        }
        for (int i = 0; i < width; i++)
        {
            var cell = new CellAddress(start.Row, start.Column + i);
            if (Span(cell) != 1 || IsLocked(cell) || (i > 0 && Raw(cell) != ""))
                throw new InvalidOperationException("Occupied or protected range.");
        }
        if (width > 1) RecordMerge(start, width, true);
    }

    private void RecordMerge(CellAddress start, int width, bool merge)
    {
        _history.Record(() =>
        {
            for (int i = 0; i < width; i++)
            {
                CellAddress address = new(start.Row, start.Column + i);
                if (merge) _merges[address] = i == 0 ? width : 0;
                else _merges.Remove(address);
            }
            merge = !merge;
        });
    }

    private bool Contains(CellAddress a) => (uint)a.Row < Rows && (uint)a.Column < Columns;
    public string? Validate(CellAddress a, string text) =>
        !CanEdit(a) ? "#REF!" :
        text.Length > 4096 ? "#SIZE!" : ValidateRules(a, text);

    public void Set(string address, string value) => Apply([(CellAddress.Parse(address), value)]);

    public void Apply(IEnumerable<(CellAddress Address, string Text)> changes)
    {
        var exchange = Prepare(changes);
        if (exchange is not null) _history.Record(exchange);
    }

    private Action? Prepare(IEnumerable<(CellAddress Address, string Text)> changes)
    {
        Dictionary<CellAddress, string> batch = [];
        int count = 0;
        foreach (var (cell, text) in changes)
        {
            if (++count > MaxBatchCells) throw new ArgumentOutOfRangeException(nameof(changes));
            if (Validate(cell, text) is { } error) throw new InvalidOperationException(error);
            batch[cell] = text;
        }
        if (batch.Count == 0) return null;
        int cells = _cells.Count;
        int characters = _characters;
        foreach (var (cell, text) in batch)
        {
            var old = Raw(cell);
            cells += (text.Length == 0 ? 0 : 1) - (old.Length == 0 ? 0 : 1);
            characters += text.Length - old.Length;
        }
        if (cells > MaxStoredCells || characters > MaxCharacters)
            throw new ArgumentOutOfRangeException(nameof(changes));
        return () =>
        {
            foreach (var (cell, text) in batch)
            {
                var old = Raw(cell);
                if (text.Length == 0) _cells.Remove(cell);
                else _cells[cell] = text;
                _characters += text.Length - old.Length;
                batch[cell] = old;
            }
            Invalidate(batch.Keys);
        };
    }

    internal void ResetCalculations()
    {
        _cache.Clear();
        _dependents.Clear();
        _sources.Clear();
        _edges = 0;
    }

    private void Invalidate(IEnumerable<CellAddress> addresses)
    {
        var dirty = new HashSet<SheetCell>();
        var queue = new Queue<SheetCell>();
        foreach (var address in addresses)
        {
            if (!_cache.ContainsKey(address) && !_sources.ContainsKey(address) && !_dependents.ContainsKey(address))
                continue;
            var cell = new SheetCell(this, address);
            if (dirty.Add(cell)) queue.Enqueue(cell);
        }
        while (queue.TryDequeue(out var cell))
        {
            var (sheet, address) = cell;
            sheet._cache.Remove(address);
            if (sheet._dependents.Remove(address, out var dependents))
                foreach (var dependent in dependents)
                    if (dirty.Add(dependent)) queue.Enqueue(dependent);
            if (!sheet._sources.Remove(address, out var sources)) continue;
            sheet._edges -= sources.Count;
            foreach (var source in sources)
            {
                if (!source.Sheet._dependents.TryGetValue(source.Address, out var links)) continue;
                links.Remove(cell);
                if (links.Count == 0) source.Sheet._dependents.Remove(source.Address);
            }
        }
    }

    private void Track(SheetCell formula, SheetCell source)
    {
        if (!_sources.TryGetValue(formula.Address, out var sources))
            _sources[formula.Address] = sources = [];
        if (sources.Contains(source)) return;
        if (_edges >= 250000) throw new InvalidOperationException("#LIMIT!");
        _edges++;
        sources.Add(source);
        if (!source.Sheet._dependents.TryGetValue(source.Address, out var dependents))
            source.Sheet._dependents[source.Address] = dependents = [];
        dependents.Add(formula);
    }

    internal void AcceptImport() => _history.ForgetHistory();

    public void Undo() => _history.Move(false);
    public void Redo() => _history.Move(true);

    public SheetTransfer Copy(SheetRegion region, bool cut = false)
    {
        CheckRegion(region);
        return new(this, region, cut);
    }

    public void Fill(CellAddress start, CellAddress end)
    {
        if (!Contains(start) || !Contains(end) || end.Row < start.Row || end.Column < start.Column)
            throw new ArgumentOutOfRangeException(nameof(end));
        if ((end.Row - start.Row + 1L) * (end.Column - start.Column + 1) > 10000)
            throw new InvalidOperationException("#SIZE!");
        var raw = Raw(start);
        Apply(from r in Enumerable.Range(0, end.Row - start.Row + 1)
              from c in Enumerable.Range(0, end.Column - start.Column + 1)
              where r != 0 || c != 0
              select (new CellAddress(start.Row + r, start.Column + c), CellAddress.Translate(raw, r, c)));
    }

    public string Display(CellAddress address)
    {
        var result = Value(address);
        var format = GetFormat(address);
        if (result is DateOnly date) return date.ToString("d", CultureInfo.CurrentCulture);
        return result is decimal n ? n.ToString(format == "D" ? "G" : format, CultureInfo.CurrentCulture)
            : result.ToString() ?? "";
    }

    public object Value(CellAddress address)
    {
        int budget = 30000;
        HashSet<SheetCell> visiting = [];
        void Consume()
        {
            if (--budget < 0 || visiting.Count > 64) throw new InvalidOperationException("#LIMIT!");
        }
        object Resolve(SheetCell cell)
        {
            Consume();
            var (sheet, a) = cell;
            if (!sheet.Contains(a)) throw new InvalidOperationException("#REF!");
            if (sheet._cache.TryGetValue(a, out var cached)) return cached;
            var raw = sheet.Raw(a);
            if (sheet.GetFormat(a) == "D" && DateOnly.TryParseExact(raw, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) return date;
            if (!raw.StartsWith('='))
                return decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var n) ? n : raw;
            if (!visiting.Add(cell)) throw new InvalidOperationException("#CYCLE!");
            object Read(string? name, CellAddress target)
            {
                var other = name is null ? sheet : sheet.Owner?.Find(name);
                if (other is null) throw new InvalidOperationException("#REF!");
                var source = new SheetCell(other, target);
                sheet.Track(cell, source);
                return Resolve(source);
            }
            try
            {
                return sheet._cache[a] = new Formula(raw, Read, Consume).Calculate();
            }
            finally
            {
                visiting.Remove(cell);
            }
        }
        try { return Resolve(new(this, address)); }
        catch (DivideByZeroException) { return "#DIV/0!"; }
        catch (InvalidOperationException e) when (e.Message.StartsWith('#')) { return e.Message; }
        catch (Exception e) when (e is FormatException or OverflowException or InvalidOperationException or ArgumentException or InvalidCastException)
        {
            return "#VALUE!";
        }
    }

    internal void MoveTo(Worksheet destination, IEnumerable<(CellAddress, string)> clear,
        IEnumerable<(CellAddress, string)> values)
    {
        var remove = Prepare(clear);
        var insert = destination.Prepare(values);
        if (remove is null || insert is null) return;
        _history.Record(() =>
        {
            remove();
            insert();
        }, destination._history);
    }
}
