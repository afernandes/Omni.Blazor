using BenchmarkDotNet.Attributes;
using Omni.Blazor.Components;

namespace Omni.Blazor.Benchmarks;

/// <summary>
/// <c>HierarchyState</c> is the shared engine behind <c>OmniDataGrid</c> and
/// <c>OmniTreeGrid</c>. Every expand, collapse and items change rebuilds the flat
/// row list, so flattening is the grid's hot path — and the one place where row
/// count multiplies allocation.
///
/// Benchmarked directly rather than through a rendered grid: bUnit would fold the
/// renderer, DI and the diff algorithm into the number, which is not what this
/// measures. The engine is <c>internal</c>, reached via InternalsVisibleTo.
/// </summary>
[MemoryDiagnoser]
public class DataGridHierarchyBenchmarks
{
    /// <summary>Row count of the flattened tree, not of the roots.</summary>
    [Params(100, 1_000, 100_000)]
    public int RowCount { get; set; }

    private Node[] _flat = [];
    private Node[] _tree = [];
    private HashSet<object> _allKeys = [];

    [GlobalSetup]
    public void Setup()
    {
        // Flat: the ordinary grid, no children at all.
        _flat = Enumerable.Range(0, RowCount).Select(i => new Node(i, [])).ToArray();

        // Each group contains one root and nine leaves. Keep the two key ranges disjoint.
        if (RowCount <= 0 || RowCount % 10 != 0)
            throw new ArgumentOutOfRangeException(nameof(RowCount));
        int roots = RowCount / 10;
        _tree = Enumerable.Range(0, roots)
            .Select(r => new Node(
                r,
                Enumerable.Range(0, 9).Select(c => new Node(roots + r * 9 + c, [])).ToArray()))
            .ToArray();

        _allKeys = _tree.Select(n => (object)n.Id).ToHashSet();
        ValidateKeys(_tree, RowCount);
        if (FlatRows() != RowCount || TreeCollapsed() != roots ||
            TreeFullyExpanded() != RowCount || RebuildOnItemsChange() != RowCount)
            throw new InvalidOperationException("Hierarchy benchmark did not materialize the expected rows.");
    }

    internal static void ValidateKeys(Node[] tree, int expected)
    {
        var keys = new HashSet<int>();
        foreach (var root in tree)
        {
            if (!keys.Add(root.Id) || root.Children.Any(child => !keys.Add(child.Id)))
                throw new InvalidOperationException("Hierarchy benchmark keys must be unique.");
        }
        if (keys.Count != expected)
            throw new InvalidOperationException("Unexpected hierarchy cardinality.");
    }

    private static HierarchyState<Node> CreateState()
    {
        // The grid supplies renderer-bound callbacks; flattening never invokes them,
        // so completed tasks keep the measurement to the engine itself.
        var state = new HierarchyState<Node>(
            () => Task.CompletedTask,
            _ => Task.CompletedTask,
            _ => Task.CompletedTask,
            action => action());

        state.Configure(
            keySelector: static n => n.Id,
            children: static n => n.Children,
            hasChildren: static n => n.Children.Length > 0,
            childrenProvider: null,
            maxChildrenPerNode: 10_000,
            maxCachedNodes: 10_000,
            maxCachedItems: 100_000,
            maxVisibleRows: 100_000,
            maxDepth: 256,
            maxConcurrentLoads: 32);

        return state;
    }

    [Benchmark(Baseline = true)]
    public int FlatRows()
    {
        using var state = CreateState();
        state.ResetData(_flat, expandedKeys: null, initiallyExpanded: null);
        return state.Rows.Count;
    }

    [Benchmark]
    public int TreeCollapsed()
    {
        using var state = CreateState();
        state.ResetData(_tree, expandedKeys: null, initiallyExpanded: null);
        return state.Rows.Count;
    }

    [Benchmark]
    public int TreeFullyExpanded()
    {
        using var state = CreateState();
        state.ResetData(_tree, _allKeys, initiallyExpanded: null);
        return state.Rows.Count;
    }

    /// <summary>
    /// Re-flattening on an items change, which is what a sorted or filtered grid
    /// does on every user interaction — the state object is reused, unlike above.
    /// </summary>
    [Benchmark]
    public int RebuildOnItemsChange()
    {
        using var state = CreateState();
        state.ResetData(_tree, _allKeys, initiallyExpanded: null);
        state.UpdateItems(_tree);
        return state.Rows.Count;
    }

    public sealed record Node(int Id, Node[] Children);
}
