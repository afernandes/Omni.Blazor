namespace GridBrowser;

public partial class Probe
{
    private static readonly Entry[] Rows = Enumerable.Range(1, 50).Select(n => new Entry(n)).ToArray();
    private readonly List<WeakReference> _removed = [];
    private object? _grid;
    private static readonly Entry[] Large = Enumerable.Range(1, 10000).Select(n => new Entry(n)).ToArray();
    private bool _operations;
    private bool _stress;
    private bool _window;
    private bool? _omni;
    private int _cycle;
    private int _live;
    private long _bytes;

    private void Show(bool omni) => _omni = omni;

    private void Remove()
    {
        if (_grid is not null) _removed.Add(new WeakReference(_grid));
        _grid = null;
        _omni = null;
    }

    private void Collect()
    {
        _bytes = GC.GetTotalMemory(true);
        _removed.RemoveAll(reference => !reference.IsAlive);
        _live = _removed.Count;
        _cycle++;
    }
}
