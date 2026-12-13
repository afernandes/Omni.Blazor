namespace Omni.Blazor.Models;

/// <summary>Bounded, sparse draft for a single page. Coordinates are zero based. Each operation is reversible as a unit.</summary>
public sealed class CellEditBuffer
{
    private readonly Dictionary<(int Row, int Column), string> _values = [];
    private readonly List<Dictionary<(int Row, int Column), string?>> _undo = [];
    private readonly List<Dictionary<(int Row, int Column), string?>> _redo = [];
    public int Count => _values.Count;
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public IEnumerable<(int Row, int Column)> Addresses => _values.Keys;
    public string? this[int row, int column] => _values.GetValueOrDefault((row, column));

    public void Apply(IEnumerable<(int Row, int Column, string Text)> edits)
    {
        var batch = new Dictionary<(int, int), string?>();
        foreach (var (row, column, text) in edits)
        {
            ArgumentNullException.ThrowIfNull(text);
            if (row < 0 || column < 0 || batch.Count >= 10000)
                throw new ArgumentOutOfRangeException(nameof(edits));
            batch[(row, column)] = text;
        }
        if (batch.Count == 0) return;
        if (_values.Count + batch.Keys.Count(k => !_values.ContainsKey(k)) > 10000 ||
            batch.Values.Sum(v => (long)v!.Length) +
                _values.Where(v => !batch.ContainsKey(v.Key)).Sum(v => (long)v.Value.Length) > 1048576)
            throw new ArgumentOutOfRangeException(nameof(edits));

        _redo.Clear();
        Exchange(batch, _undo);
    }

    public void Undo() => Move(_undo, _redo);
    public void Redo() => Move(_redo, _undo);

    public void Clear()
    {
        _values.Clear();
        ForgetHistory();
    }

    /// <summary>Keep current values as a new baseline after access or structure changes.</summary>
    public void ForgetHistory()
    {
        _undo.Clear();
        _redo.Clear();
    }

    private void Move(List<Dictionary<(int, int), string?>> from, List<Dictionary<(int, int), string?>> to)
    {
        if (from.Count == 0) return;
        var batch = from[^1];
        from.RemoveAt(from.Count - 1);
        Exchange(batch, to);
    }

    private void Exchange(Dictionary<(int, int), string?> batch, List<Dictionary<(int, int), string?>> history)
    {
        foreach (var (key, value) in batch)
        {
            batch[key] = _values.GetValueOrDefault(key);
            if (value is null) _values.Remove(key);
            else _values[key] = value;
        }
        if (history.Count == 10) history.RemoveAt(0);
        history.Add(batch);
    }
}
