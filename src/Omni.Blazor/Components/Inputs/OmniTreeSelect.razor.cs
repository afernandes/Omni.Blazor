using Microsoft.AspNetCore.Components;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniTreeSelect<TValue> where TValue : notnull
{
    /// <summary>Root items for a data-bound tree. Nodes must be assignable to TValue.</summary>
    [Parameter] public IEnumerable<TValue>? Data { get; set; }

    /// <summary>Inline OmniTreeItem nodes with typed values, or OmniTreeLevel definitions.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Propagate checks to descendants.</summary>
    [Parameter] public bool AllowCheckChildren { get; set; } = true;

    /// <summary>Check a parent when all its descendants are checked.</summary>
    [Parameter] public bool AllowCheckParents { get; set; } = true;

    /// <summary>Load one level on expansion. Use stable unique node values and increment ProviderVersion when roots change.</summary>
    [Parameter] public Func<TValue, CancellationToken, ValueTask<IReadOnlyList<TValue>>>? ChildrenProvider { get; set; }

    /// <summary>Identify expandable nodes in provider mode.</summary>
    [Parameter] public Func<TValue, bool>? HasChildren { get; set; }

    /// <summary>Display label for provider nodes.</summary>
    [Parameter] public Func<TValue, string>? TextSelector { get; set; }

    /// <summary>Return all descendant keys, including unloaded descendants, for branch selection.</summary>
    [Parameter] public Func<TValue, IEnumerable<TValue>>? DescendantKeys { get; set; }

    /// <summary>Only allow leaf selection in provider mode.</summary>
    [Parameter] public bool LeafOnly { get; set; }

    /// <summary>Replace visible roots with matching root-to-result paths. Null restores normal browsing.</summary>
    [Parameter] public IReadOnlyList<IReadOnlyList<TValue>>? SearchPaths { get; set; }

    /// <summary>Invalidate loaded branches when the backing dataset changes.</summary>
    [Parameter] public long ProviderVersion { get; set; }

    /// <summary>Display the tree in a popover instead of inline.</summary>
    [Parameter] public bool Dropdown { get; set; }

    /// <summary>Provider failure notification. Collapse and expand to retry.</summary>
    [Parameter] public EventCallback<Exception> LoadFailed { get; set; }

    private readonly Dictionary<TValue, CancellationTokenSource> _requests = [];
    private readonly Dictionary<TValue, IReadOnlyList<TValue>> _children = [];
    private readonly HashSet<TValue> _failed = [];
    private readonly Dictionary<TValue, List<TValue>> _matches = [];
    private readonly List<TValue> _roots = [];
    private readonly Dictionary<TValue, TValue> _parents = [];
    private int _generation;
    private bool _open;

    /// <summary>Tracks provider identity and externally supplied search paths.</summary>
    public OmniTreeSelect()
    {
        RegisterParameter<bool>("TreeBlocked")
            .WithParameter(() => Disabled || ReadOnly)
            .WithChangeHandler(_ =>
            {
                if (Disabled || ReadOnly) Toggle(false);
            }).Attach();
        RegisterParameter<object>("TreeSource")
            .WithParameter(() => (ChildrenProvider, ProviderVersion, SearchPaths))
            .WithChangeHandler(_ =>
            {
                CancelLoads();
                _generation++;
                _children.Clear();
                _failed.Clear();
                _matches.Clear();
                _roots.Clear();
                _parents.Clear();
                if (SearchPaths is not null)
                {
                    foreach (var path in SearchPaths)
                    {
                        if (path.Count == 0) continue;
                        if (path.Distinct().Count() != path.Count)
                            throw new ArgumentException(nameof(SearchPaths));
                        if (_parents.ContainsKey(path[0])) throw new ArgumentException(nameof(SearchPaths));
                        if (!_roots.Contains(path[0])) _roots.Add(path[0]);
                        for (var index = 1; index < path.Count; index++)
                        {
                            if (_roots.Contains(path[index]) || (_parents.TryGetValue(path[index], out var parent)
                                && !EqualityComparer<TValue>.Default.Equals(parent, path[index - 1])))
                                throw new ArgumentException(nameof(SearchPaths));
                            _parents[path[index]] = path[index - 1];
                            if (!_matches.TryGetValue(path[index - 1], out var branch))
                                _matches[path[index - 1]] = branch = [];
                            if (!branch.Contains(path[index])) branch.Add(path[index]);
                        }
                    }
                }
                StateHasChanged();
            }).Attach();
    }

    private bool Branch(TValue key) => HasChildren?.Invoke(key) ?? true;
    private bool Expandable(object key) => SearchPaths is null ? Branch((TValue)key) : _matches.ContainsKey((TValue)key);
    private bool Checkable(object key) => !Branch((TValue)key) || (!LeafOnly && DescendantKeys is not null);
    private IEnumerable<object> Descendants(object key) => DescendantKeys!((TValue)key).Cast<object>();
    private string Label(object key) => TextSelector?.Invoke((TValue)key) ?? key.ToString() ?? string.Empty;
    private System.Collections.IEnumerable? Children(object key) => SearchPaths is null
        ? _children.GetValueOrDefault((TValue)key)
        : _matches.GetValueOrDefault((TValue)key);

    private async Task ExpandAsync(TreeExpandEventArgs args)
    {
        if (args.Value is not TValue key || ChildrenProvider is null || SearchPaths is not null ||
            Disabled || ReadOnly || _requests.ContainsKey(key) || _children.ContainsKey(key)) return;

        using var source = new CancellationTokenSource();
        _requests.Add(key, source);
        _failed.Remove(key);
        try
        {
            var children = await ChildrenProvider(key, source.Token);
            if (source.IsCancellationRequested) return;
            if (children.Contains(key) || children.Distinct().Count() != children.Count)
                throw new InvalidOperationException(nameof(ChildrenProvider));
            foreach (var child in children)
                if (_parents.ContainsKey(child) || Data?.Contains(child) == true)
                    throw new InvalidOperationException(nameof(ChildrenProvider));
            foreach (var child in children) _parents.Add(child, key);
            _children[key] = children.ToArray();
        }
        catch (Exception error)
        {
            if (source.IsCancellationRequested) return;
            _failed.Add(key);
            await LoadFailed.InvokeAsync(error);
        }
        finally
        {
            if (_requests.GetValueOrDefault(key) == source) _requests.Remove(key);
        }
    }

    private void Collapse(TreeEventArgs args)
    {
        if (args.Value is not TValue key) return;
        _failed.Remove(key);
        if (_requests.Remove(key, out var source)) source.Cancel();
    }

    private void Toggle(bool open)
    {
        _open = open && !Disabled && !ReadOnly;
        if (!_open) CancelLoads();
    }

    private void CancelLoads()
    {
        var pending = _requests.Values.ToArray();
        _requests.Clear();
        foreach (var source in pending) source.Cancel();
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        CancelLoads();
        base.Dispose();
    }

    private string RootCss => CssBuilder.Default("omni-tree-select").AddClass(Class).Build();

    private Task OnCheckedAsync(IEnumerable<object> values) =>
        Disabled || ReadOnly ? Task.CompletedTask : SetValueAsync(values.Cast<TValue>()
            .Where(key => ChildrenProvider is null || !LeafOnly || !Branch(key)).ToArray());
}
