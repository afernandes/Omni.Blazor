using System.Globalization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Spreadsheet;

/// <summary>A sparse worksheet. Values are invariant text, decimals or formulas. Own it on the UI dispatcher.</summary>
public sealed partial class Worksheet
{
    private readonly CellEditBuffer _cells = new();
    private readonly Dictionary<CellAddress, object> _cache = [];
    private readonly Dictionary<CellAddress, HashSet<CellAddress>> _dependencies = [];
    private readonly HashSet<CellAddress> _locked = [];
    private readonly Dictionary<CellAddress, string> _formats = [];
    private readonly Dictionary<CellAddress, int> _merges = [];
    public string Name { get; }
    public int Rows { get; }
    public int Columns { get; }
    public IEnumerable<CellAddress> Used => _cells.Addresses.Select(k => new CellAddress(k.Row, k.Column));
    public bool CanUndo => _cells.CanUndo;
    public bool CanRedo => _cells.CanRedo;
    public Func<CellAddress, string, string?>? Validator
    {
        get;
        set
        {
            if (field != value) _cells.ForgetHistory();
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

    public string Raw(CellAddress address) => _cells[address.Row, address.Column] ?? "";
    public void Protect(CellAddress address, bool locked = true)
    {
        if (!Contains(address)) throw new ArgumentOutOfRangeException(nameof(address));
        if (locked ? _locked.Add(address) : _locked.Remove(address))
            _cells.ForgetHistory();
    }

    public void Format(CellAddress address, string format)
    {
        if (format is not ("N2" or "C2" or "P2" or "G")) throw new ArgumentException(nameof(format));
        if (!CanEdit(address)) throw new InvalidOperationException("#REF!");
        _formats[address] = format;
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
            for (int i = 0; i < old; i++) _merges.Remove(new(start.Row, start.Column + i));
            return;
        }
        for (int i = 0; i < width; i++)
        {
            var cell = new CellAddress(start.Row, start.Column + i);
            if (Span(cell) != 1 || IsLocked(cell) || (i > 0 && Raw(cell) != ""))
                throw new InvalidOperationException("Occupied or protected range.");
        }
        _cells.ForgetHistory();
        for (int i = 0; i < width; i++) _merges[new(start.Row, start.Column + i)] = i == 0 ? width : 0;
    }

    private bool Contains(CellAddress a) => (uint)a.Row < Rows && (uint)a.Column < Columns;
    public string? Validate(CellAddress a, string text) =>
        !CanEdit(a) ? "#REF!" :
        text.Length > 4096 ? "#SIZE!" : ValidateRules(a, text);

    public void Set(string address, string value) => Apply([(CellAddress.Parse(address), value)]);

    public void Apply(IEnumerable<(CellAddress Address, string Text)> changes)
    {
        var batch = changes.Take(10001).ToArray();
        if (batch.Length > 10000) throw new ArgumentOutOfRangeException(nameof(changes));
        foreach (var (cell, text) in batch)
            if (Validate(cell, text) is { } error) throw new InvalidOperationException(error);
        _cells.Apply(batch.Select(e => (e.Address.Row, e.Address.Column, e.Text)));
        var dirty = batch.Select(e => e.Address).ToHashSet();
        var queue = new Queue<CellAddress>(dirty);
        while (queue.TryDequeue(out var changed))
        {
            _cache.Remove(changed);
            if (!_dependencies.Remove(changed, out var dependents)) continue;
            foreach (var item in dependents)
                if (dirty.Add(item)) queue.Enqueue(item);
        }
        foreach (var pair in _dependencies.ToArray())
        {
            pair.Value.ExceptWith(dirty);
            if (pair.Value.Count == 0) _dependencies.Remove(pair.Key);
        }
    }

    public void Undo() { _cells.Undo(); Reset(); }
    public void Redo() { _cells.Redo(); Reset(); }
    private void Reset() { _cache.Clear(); _dependencies.Clear(); }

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
        return result is decimal n ? n.ToString(_formats.GetValueOrDefault(address, "G"), CultureInfo.CurrentCulture)
            : result.ToString() ?? "";
    }

    public object Value(CellAddress address)
    {
        int budget = 30000;
        HashSet<CellAddress> visiting = [];
        void Consume()
        {
            if (--budget < 0 || visiting.Count > 64 || _dependencies.Count > 100000)
                throw new InvalidOperationException("#LIMIT!");
        }
        object Resolve(CellAddress a)
        {
            Consume();
            if (!Contains(a)) throw new InvalidOperationException("#REF!");
            if (_cache.TryGetValue(a, out var cached)) return cached;
            var raw = Raw(a);
            if (!raw.StartsWith('='))
                return decimal.TryParse(raw, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var n) ? n : raw;
            if (!visiting.Add(a)) throw new InvalidOperationException("#CYCLE!");
            object Read(CellAddress target)
            {
                if (!_dependencies.TryGetValue(target, out var set)) _dependencies[target] = set = [];
                set.Add(a);
                return Resolve(target);
            }
            try
            {
                return _cache[a] = new Formula(raw, Read, Consume).Calculate();
            }
            finally
            {
                visiting.Remove(a);
            }
        }
        try { return Resolve(address); }
        catch (DivideByZeroException) { return "#DIV/0!"; }
        catch (InvalidOperationException e) when (e.Message.StartsWith('#')) { return e.Message; }
        catch (Exception e) when (e is FormatException or OverflowException or InvalidOperationException or ArgumentException or InvalidCastException)
        {
            return "#VALUE!";
        }
    }
}
