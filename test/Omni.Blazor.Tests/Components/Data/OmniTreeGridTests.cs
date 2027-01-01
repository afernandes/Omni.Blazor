using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Reporting;
using Omni.Blazor.Spreadsheet;

namespace Omni.Blazor.Tests.Components.Data;

public class OmniTreeGridTests : TestContextBase
{
    [Fact]
    public void Renders_in_memory_hierarchy_columns_and_cross_cutting_attributes()
    {
        var roots = CreateTree();
        var cut = RenderGrid(roots, parameters => parameters
            .Add(component => component.Children, node => node.Children)
            .Add(component => component.HasChildren, node => node.Children.Count > 0)
            .Add(component => component.InitiallyExpanded, node => node.Id == "root")
            .Add(component => component.Class, "custom-tree-grid")
            .Add(component => component.Style, "max-height: 30rem")
            .AddUnmatched("data-testid", "tree-grid"));

        cut.WaitForAssertion(() =>
        {
            var root = cut.Find("section.omni-tree-grid");
            Assert.Contains("custom-tree-grid", root.ClassName);
            Assert.Equal("max-height: 30rem", root.GetAttribute("style"));
            Assert.Equal("tree-grid", root.GetAttribute("data-testid"));
            Assert.Equal(3, cut.FindAll(".omni-tree-grid-row").Count);
            Assert.Equal(2, cut.FindAll("thead th").Count);

            // Ausente, aria-selected significaria "linha não selecionável".
            Assert.All(cut.FindAll(".omni-tree-grid-row"),
                linha => Assert.Equal("false", linha.GetAttribute("aria-selected")));
        });
    }

    [Fact]
    public void Toggle_collapses_and_expands_descendants()
    {
        var roots = CreateTree();
        var cut = RenderGrid(roots, parameters => parameters
            .Add(component => component.Children, node => node.Children)
            .Add(component => component.HasChildren, node => node.Children.Count > 0)
            .Add(component => component.InitiallyExpanded, node => node.Id == "root"));

        cut.WaitForAssertion(() => Assert.Equal(3, cut.FindAll(".omni-tree-grid-row").Count));
        cut.Find(".omni-tree-grid-toggle").Click();
        Assert.Single(cut.FindAll(".omni-tree-grid-row"));

        cut.Find(".omni-tree-grid-toggle").Click();
        Assert.Equal(3, cut.FindAll(".omni-tree-grid-row").Count);
    }

    [Fact]
    public void Row_selection_supports_two_way_callback()
    {
        Node? selected = null;
        var cut = RenderGrid(CreateTree(), parameters => parameters
            .Add(component => component.Children, node => node.Children)
            .Add(component => component.SelectedItemChanged,
                EventCallback.Factory.Create<Node?>(this, node => selected = node)));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".omni-tree-grid-row")));
        cut.Find(".omni-tree-grid-row").Click();

        Assert.Equal("root", selected?.Id);
        Assert.Contains("omni-tree-grid-row-selected", cut.Find(".omni-tree-grid-row").ClassName);
    }

    [Fact]
    public async Task Concurrent_expands_share_one_lazy_request()
    {
        var root = new Node("root", "Raiz");
        var completion = new TaskCompletionSource<IReadOnlyList<Node>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        HierarchyChildrenProvider<Node> provider = (_, _) =>
        {
            calls++;
            return new(completion.Task);
        };

        var cut = RenderGrid([root], parameters => parameters
            .Add(component => component.HasChildren, _ => true)
            .Add(component => component.ChildrenProvider, provider));

        Task first = Task.CompletedTask;
        Task second = Task.CompletedTask;
        await cut.InvokeAsync(() =>
        {
            first = cut.Instance.ExpandAsync(root);
            second = cut.Instance.ExpandAsync(root);
        });

        Assert.Equal(1, calls);
        completion.SetResult([new("child", "Filho")]);
        await Task.WhenAll(first, second);

        Assert.Equal(1, calls);
        Assert.Equal(2, cut.Instance.VisibleRowCount);
    }

    [Fact]
    public async Task Collapse_cancels_pending_node_load()
    {
        var root = new Node("root", "Raiz");
        CancellationToken observed = default;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        HierarchyChildrenProvider<Node> provider = async (_, token) =>
        {
            observed = token;
            started.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return [];
        };

        var cut = RenderGrid([root], parameters => parameters
            .Add(component => component.HasChildren, _ => true)
            .Add(component => component.ChildrenProvider, provider));

        Task expansion = Task.CompletedTask;
        await cut.InvokeAsync(() => { expansion = cut.Instance.ExpandAsync(root); });
        await started.Task;
        await cut.InvokeAsync(() => cut.Instance.CollapseAsync(root));
        await expansion;

        Assert.True(observed.IsCancellationRequested);
        Assert.False(cut.Instance.IsLoading);
    }

    [Fact]
    public void Visible_row_limit_bounds_pathological_hierarchies()
    {
        var children = Enumerable.Range(0, 20)
            .Select(index => new Node(index.ToString(), $"Filho {index}"))
            .ToList();
        var root = new Node("root", "Raiz", children);
        var cut = RenderGrid([root], parameters => parameters
            .Add(component => component.Children, node => node.Children)
            .Add(component => component.HasChildren, node => node.Children.Count > 0)
            .Add(component => component.InitiallyExpanded, node => node.Id == "root")
            .Add(component => component.MaxVisibleRows, 3));

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(3, cut.FindAll(".omni-tree-grid-row").Count);
            Assert.NotNull(cut.Find(".omni-tree-grid-limit"));
        });
    }

    [Fact]
    public void Controlled_expanded_keys_trigger_lazy_loading_after_render()
    {
        var root = new Node("root", "Raiz");
        var calls = 0;
        HierarchyChildrenProvider<Node> provider = (_, _) =>
        {
            calls++;
            return ValueTask.FromResult<IReadOnlyList<Node>>([new("child", "Filho")]);
        };

        var cut = RenderGrid([root], parameters => parameters
            .Add(component => component.HasChildren, _ => true)
            .Add(component => component.ChildrenProvider, provider)
            .Add(component => component.ExpandedKeys, new object[] { "root" }));

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(1, calls);
            Assert.Equal(2, cut.Instance.VisibleRowCount);
        });
    }

    [Fact]
    public async Task Lazy_cache_evicts_least_recently_used_parent()
    {
        var firstRoot = new Node("first", "Primeiro");
        var secondRoot = new Node("second", "Segundo");
        var calls = new Dictionary<string, int>();
        HierarchyChildrenProvider<Node> provider = (parent, _) =>
        {
            calls[parent.Id] = calls.GetValueOrDefault(parent.Id) + 1;
            return ValueTask.FromResult<IReadOnlyList<Node>>(
                [new($"{parent.Id}-child", $"Filho de {parent.Name}")]);
        };

        var cut = RenderGrid([firstRoot, secondRoot], parameters => parameters
            .Add(component => component.HasChildren, node => !node.Id.EndsWith("-child", StringComparison.Ordinal))
            .Add(component => component.ChildrenProvider, provider)
            .Add(component => component.MaxCachedNodes, 1)
            .Add(component => component.MaxCachedItems, 10));

        await cut.InvokeAsync(() => cut.Instance.ExpandAsync(firstRoot));
        await cut.InvokeAsync(() => cut.Instance.CollapseAsync(firstRoot));
        await cut.InvokeAsync(() => cut.Instance.ExpandAsync(secondRoot));
        await cut.InvokeAsync(() => cut.Instance.CollapseAsync(secondRoot));
        await cut.InvokeAsync(() => cut.Instance.ExpandAsync(firstRoot));

        Assert.Equal(2, calls["first"]);
        Assert.Equal(1, cut.Instance.CachedNodeCount);
        Assert.Equal(1, cut.Instance.CachedItemCount);
    }

    [Fact]
    public void Duplicate_keys_and_cycles_do_not_duplicate_visible_rows()
    {
        var root = new Node("root", "Raiz");
        root.Children.Add(root);
        var cut = RenderGrid([root], parameters => parameters
            .Add(component => component.Children, node => node.Children)
            .Add(component => component.HasChildren, _ => true)
            .Add(component => component.InitiallyExpanded, _ => true));

        cut.WaitForAssertion(() =>
        {
            Assert.Single(cut.FindAll(".omni-tree-grid-row"));
            Assert.Equal(1, cut.Instance.VisibleRowCount);
        });
    }

    [Fact]
    public async Task Pending_lazy_loads_respect_the_parallelism_limit()
    {
        Node[] roots = Enumerable.Range(0, 6)
            .Select(index => new Node($"root-{index}", $"Raiz {index}"))
            .ToArray();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var twoStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var active = 0;
        var maximum = 0;
        var calls = 0;
        HierarchyChildrenProvider<Node> provider = async (node, token) =>
        {
            Interlocked.Increment(ref calls);
            var current = Interlocked.Increment(ref active);
            UpdateMaximum(ref maximum, current);
            if (current >= 2) twoStarted.TrySetResult();
            try
            {
                await release.Task.WaitAsync(token);
                return [new($"{node.Id}-child", "Filho")];
            }
            finally
            {
                Interlocked.Decrement(ref active);
            }
        };

        var cut = RenderGrid(roots, parameters => parameters
            .Add(component => component.HasChildren, node => !node.Id.EndsWith("-child", StringComparison.Ordinal))
            .Add(component => component.ChildrenProvider, provider)
            .Add(component => component.ExpandedKeys, roots.Select(node => (object)node.Id).ToArray())
            .Add(component => component.MaxConcurrentLoads, 2));

        await twoStarted.Task.WaitAsync(
            TimeSpan.FromSeconds(5),
            Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(2, Volatile.Read(ref maximum));
        Assert.Equal(2, Volatile.Read(ref calls));

        release.TrySetResult();
        cut.WaitForAssertion(() => Assert.Equal(12, cut.Instance.VisibleRowCount));
        Assert.Equal(6, calls);
    }

    [Fact]
    public async Task Dispose_cancels_pending_load_and_makes_late_completion_harmless()
    {
        var root = new Node("root", "Raiz");
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observed = default;
        HierarchyChildrenProvider<Node> provider = async (_, token) =>
        {
            observed = token;
            started.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return [];
        };
        var cut = RenderGrid([root], parameters => parameters
            .Add(component => component.HasChildren, _ => true)
            .Add(component => component.ChildrenProvider, provider));

        Task expansion = Task.CompletedTask;
        await cut.InvokeAsync(() => { expansion = cut.Instance.ExpandAsync(root); });
        await started.Task.WaitAsync(
            TimeSpan.FromSeconds(3),
            Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(cut.Instance.Dispose);
        await expansion.WaitAsync(
            TimeSpan.FromSeconds(3),
            Xunit.TestContext.Current.CancellationToken);

        Assert.True(observed.IsCancellationRequested);
    }

    [Fact]
    public async Task ExpandAsync_ProviderIgnoresCancellation_DiscardsLateChildrenAfterDisposal()
    {
        var root = new Node("parent", "Parent");
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        HierarchyChildrenProvider<Node> provider = async (_, _) =>
        {
            calls++;
            started.TrySetResult();
            await release.Task;
            return [new Node("late", "Late child")];
        };
        var cut = RenderGrid([root], p => p.Add(g => g.HasChildren, _ => true)
            .Add(g => g.ChildrenProvider, provider));
        Task load = Task.CompletedTask;
        await cut.InvokeAsync(() => { load = cut.Instance.ExpandAsync(root); });
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(cut.Instance.Dispose);
        var renders = cut.RenderCount;
        release.SetResult();
        await load.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(() => cut.Instance.ExpandAsync(root));
        Assert.Equal(1, calls);
        Assert.Equal(renders, cut.RenderCount);
        Assert.DoesNotContain("Late child", cut.Markup);
    }

    [Fact]
    public async Task Failed_load_is_observed_and_retry_replaces_the_error_row()
    {
        var root = new Node("root", "Raiz");
        var calls = 0;
        Exception? captured = null;
        HierarchyChildrenProvider<Node> provider = (_, _) =>
        {
            calls++;
            if (calls == 1) throw new InvalidOperationException("Falha simulada");
            return ValueTask.FromResult<IReadOnlyList<Node>>([new("child", "Filho")]);
        };
        var cut = RenderGrid([root], parameters => parameters
            .Add(component => component.HasChildren, node => node.Id == "root")
            .Add(component => component.ChildrenProvider, provider)
            .Add(component => component.LoadFailed,
                EventCallback.Factory.Create<Exception>(this, exception => captured = exception)));

        await cut.InvokeAsync(() => cut.Instance.ExpandAsync(root));
        Assert.IsType<InvalidOperationException>(captured);
        Assert.Equal(1, calls);
        Assert.Equal(1, cut.Instance.ErrorCount);
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find(".omni-tree-grid-error-row")));

        Assert.Equal(cut.FindAll("table tr").Count.ToString(), cut.Find("table").GetAttribute("aria-rowcount"));
        cut.Find(".omni-tree-grid-error-row button").Click();
        cut.WaitForAssertion(() =>
        {
            Assert.Empty(cut.FindAll(".omni-tree-grid-error-row"));
            Assert.Equal(2, cut.Instance.VisibleRowCount);
            Assert.Equal("3", cut.Find("table").GetAttribute("aria-rowcount"));
        });
        Assert.Equal(2, calls);
    }

    private IRenderedComponent<OmniTreeGrid<Node>> RenderGrid(
        IEnumerable<Node> items,
        Action<ComponentParameterCollectionBuilder<OmniTreeGrid<Node>>>? configure = null)
    {
        return Render<OmniTreeGrid<Node>>(parameters =>
        {
            parameters
                .Add(component => component.Items, items)
                .Add(component => component.KeySelector, node => node.Id)
                .Add(component => component.Columns, Columns());
            configure?.Invoke(parameters);
        });
    }

    private static RenderFragment Columns() => builder =>
    {
        builder.OpenComponent<OmniTreeGridColumn<Node>>(0);
        builder.AddAttribute(1, nameof(OmniTreeGridColumn<Node>.Title), "Nome");
        builder.AddAttribute(2, nameof(OmniTreeGridColumn<Node>.TextSelector),
            (Func<Node, string?>)(node => node.Name));
        builder.AddAttribute(3, nameof(OmniTreeGridColumn<Node>.IsHierarchyAnchor), true);
        builder.AddAttribute(4, nameof(OmniTreeGridColumn<Node>.EditTemplate),
            (RenderFragment<Node>)(node => content => content.AddContent(0, $"Editing {node.Name}")));
        builder.CloseComponent();

        builder.OpenComponent<OmniTreeGridColumn<Node>>(4);
        builder.AddAttribute(5, nameof(OmniTreeGridColumn<Node>.Title), "Código");
        builder.AddAttribute(6, nameof(OmniTreeGridColumn<Node>.TextSelector),
            (Func<Node, string?>)(node => node.Id));
        builder.CloseComponent();
    };

    private static Node[] CreateTree() =>
    [
        new("root", "Raiz",
        [
            new("one", "Primeiro"),
            new("two", "Segundo")
        ])
    ];

    private sealed record Node(string Id, string Name, List<Node>? ChildNodes = null)
    {
        public List<Node> Children { get; } = ChildNodes ?? [];
    }

    [Fact]
    public async Task ExpandAsync_RemoteChildrenExceedLimit_ReportsTruncationUntilCollapsed()
    {
        var root = new Node("root", "Root");
        var grid = RenderGrid([root], p => p.Add(g => g.HasChildren, node => node == root)
            .Add(g => g.MaxChildrenPerNode, 2)
            .Add(g => g.ChildrenProvider, (_, _) => ValueTask.FromResult<IReadOnlyList<Node>>(
                [new("1", "First"), new("2", "Second"), new("3", "Third")])));
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(root));
        Assert.Equal(3, grid.FindAll(".omni-tree-grid-row").Count);
        Assert.Contains("2", grid.Find(".omni-tree-grid-limit").TextContent);
        await grid.InvokeAsync(() => grid.Instance.CollapseAsync(root));
        Assert.Empty(grid.FindAll(".omni-tree-grid-limit"));
    }

    [Fact]
    public void Render_TruncatedRoots_FillsWindowWithVisibleChildren()
    {
        var root = new Node("root", "Root", [new("1", "First"), new("2", "Second")]);
        var grid = RenderGrid([root, new("3", "Third"), new("4", "Fourth"), new("5", "Fifth")], p => p
            .Add(g => g.Children, node => node.Children)
            .Add(g => g.InitiallyExpanded, node => node == root)
            .Add(g => g.MaxVisibleRows, 3));
        Assert.Contains("Second", grid.Markup);
        Assert.DoesNotContain("Third", grid.Markup);
        Assert.Single(grid.FindAll(".omni-tree-grid-limit"));
    }

    private static void UpdateMaximum(ref int maximum, int candidate)
    {
        var observed = Volatile.Read(ref maximum);
        while (candidate > observed)
        {
            var original = Interlocked.CompareExchange(ref maximum, candidate, observed);
            if (original == observed) return;
            observed = original;
        }
    }

    [Fact]
    public void ResolveTabStop_HiddenSelection_LeavesOneFocusableRoot()
    {
        var roots = CreateTree();
        var grid = RenderGrid(roots, p => p.Add(g => g.Children, node => node.Children)
            .Add(g => g.SelectedItem, roots[0].Children[0]));
        Assert.Equal("0", grid.Find("tbody tr").GetAttribute("tabindex"));
        Assert.Single(grid.FindAll("tbody tr[tabindex='0']"));
    }

    [Fact]
    public async Task SetTreeViewport_LargeTree_RestrictsRowsAndPreservesKeyboardSelection()
    {
        var roots = Enumerable.Range(0, 500).Select(i => new Node(i.ToString(), $"Item {i}")).ToArray();
        var grid = RenderGrid(roots, p => p.Add(g => g.Virtualize, true).Add(g => g.ViewportRows, 10));
        Assert.Equal(14, grid.FindAll(".omni-tree-grid-row").Count);
        await grid.InvokeAsync(() => grid.Instance.SetTreeViewport(200));
        Assert.Equal(18, grid.FindAll(".omni-tree-grid-row").Count);
        grid.Find("tr[tabindex='0']").KeyDown("End");
        var last = grid.Find("tr[tabindex='0']");
        Assert.Equal("501", last.GetAttribute("aria-rowindex"));
        last.KeyDown("Enter");
        Assert.Equal(roots[^1], grid.Instance.SelectedItem);
        grid.Find("tr[tabindex='0']").KeyDown("Home");
        Assert.Equal("2", grid.Find("tr[tabindex='0']").GetAttribute("aria-rowindex"));
    }

    [Fact]
    public async Task LoadMoreAsync_TwoPages_AppendsOnceAndStopsAtTotal()
    {
        var root = new Node("root", "Root");
        var offsets = new List<int>();
        var grid = RenderGrid([root], p => p.Add(g => g.HasChildren, node => node == root)
            .Add(g => g.ChildrenPageSize, 1)
            .Add(g => g.ChildrenPageProvider, (_, request, _) =>
            {
                offsets.Add(request.Skip);
                Assert.Equal(1, request.Take);
                return ValueTask.FromResult(new OmniItemsPage<Node>([new(request.Skip.ToString(), "Child")], 2));
            }));
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(root));
        grid.Find(".omni-tree-more").Click();
        await grid.InvokeAsync(() => grid.Instance.LoadMoreAsync(root));
        Assert.Equal(new[] { 0, 1 }, offsets);
        Assert.Equal(3, grid.Instance.VisibleRowCount);
        Assert.Empty(grid.FindAll(".omni-tree-more"));
    }

    [Fact]
    public async Task LoadMoreAsync_DuplicateKey_KeepsPreviousPage()
    {
        var root = new Node("root", "Root");
        var grid = RenderGrid([root], p => p.Add(g => g.HasChildren, node => node == root)
            .Add(g => g.ChildrenPageProvider, (_, _, _) =>
                ValueTask.FromResult(new OmniItemsPage<Node>([new("1", "First")], 2))));
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(root));
        await grid.InvokeAsync(() => grid.Instance.LoadMoreAsync(root));
        Assert.Equal(2, grid.Instance.VisibleRowCount);
        Assert.Single(grid.FindAll(".omni-tree-grid-error-row"));
    }

    [Fact]
    public void Filter_CollapsedAncestor_RevealsPathAndRestoresExpansion()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.Children, node => node.Children)
            .Add(g => g.Filter, node => node.Name.Contains("Segundo")));
        Assert.Equal(2, grid.Instance.VisibleRowCount);
        Assert.Contains("Raiz", grid.Markup);
        Assert.Contains("Segundo", grid.Markup);
        Assert.DoesNotContain("Primeiro", grid.Markup);
        grid.Render(p => p.Add(g => g.Filter, (Func<Node, bool>?)null));
        Assert.Equal(1, grid.Instance.VisibleRowCount);
    }

    [Fact]
    public void LevelComparer_DescendingChildren_KeepsRootFirst()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.Children, node => node.Children)
            .Add(g => g.InitiallyExpanded, _ => true)
            .Add(g => g.LevelComparer, level => level == 1
                ? Comparer<Node>.Create((a, b) => string.CompareOrdinal(b.Name, a.Name)) : null));
        var rows = grid.FindAll("tbody tr");
        Assert.Contains("Raiz", rows[0].TextContent);
        Assert.Contains("Segundo", rows[1].TextContent);
        Assert.Contains("Primeiro", rows[2].TextContent);
    }

    [Fact]
    public async Task ApplyLayoutAsync_SerializedState_RestoresKeysAndValidatesColumnsAtomically()
    {
        var roots = CreateTree();
        var grid = RenderGrid(roots, p => p.Add(g => g.Children, node => node.Children)
            .Add(g => g.InitiallyExpanded, node => node == roots[0])
            .Add(g => g.SelectedItem, roots[0].Children[1]));
        var saved = grid.Instance.CaptureLayout() with { Columns = ["Código"] };
        var json = System.Text.Json.JsonSerializer.Serialize(saved);
        var restored = System.Text.Json.JsonSerializer.Deserialize<TreeGridLayout>(json)!;
        await grid.InvokeAsync(() => grid.Instance.CollapseAllAsync());
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(restored, id => roots[0].Children.Find(x => x.Id == id))));
        Assert.Equal(3, grid.Instance.VisibleRowCount);
        Assert.Equal("Código", Assert.Single(grid.FindAll("th")).TextContent);
        Assert.Contains("two", grid.Find("tr[aria-selected=true]").TextContent);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(saved with { Columns = ["bad"] }, _ => null)));
        Assert.Single(grid.FindAll("th"));
    }

    [Fact]
    public async Task GetExportTable_VirtualTree_ExportsOffscreenDepthToBothFormats()
    {
        var roots = Enumerable.Range(0, 20).Select(i => new Node($"r{i}", $"Root{i}",
            [new($"c{i}", $"Child{i}")])).ToArray();
        var grid = RenderGrid(roots, p => p.Add(g => g.Virtualize, true)
            .Add(g => g.Children, node => node.Children).Add(g => g.InitiallyExpanded, _ => true));
        var token = Xunit.TestContext.Current.CancellationToken;
        Assert.DoesNotContain("Child19", grid.Markup);
        var table = grid.Instance.GetExportTable(cancellationToken: token);
        Assert.Equal(41, table.Count);
        Assert.Equal(2, table[^1][0]);
        Assert.Equal("Child19", table[^1][1]);
        Assert.Throws<InvalidOperationException>(() => grid.Instance.GetExportTable(10, token));
        using var xlsx = new MemoryStream();
        await grid.InvokeAsync(() => grid.Instance.ExportXlsxAsync(xlsx, token));
        xlsx.Position = 0;
        using var archive = new System.IO.Compression.ZipArchive(xlsx);
        using var reader = new StreamReader(archive.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        Assert.Contains("Child19", await reader.ReadToEndAsync(token));
        using var pdf = new MemoryStream();
        await grid.InvokeAsync(() => grid.Instance.ExportPdfAsync(pdf, new GridPdfOptions("Tree"), token));
        Assert.Contains(Convert.ToHexString("Child19"u8), System.Text.Encoding.ASCII.GetString(pdf.ToArray()));
    }

    [Fact]
    public async Task ExpandAsync_VirtualProviderFailure_KeepsBoundedWindowAndRetry()
    {
        var roots = Enumerable.Range(0, 100).Select(i => new Node(i.ToString(), "Root")).ToArray();
        var grid = RenderGrid(roots, p => p.Add(g => g.Virtualize, true).Add(g => g.HasChildren, _ => true)
            .Add(g => g.ChildrenPageProvider, (_, _, _) => throw new InvalidOperationException("Failed")));
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(roots[0]));
        Assert.Equal(16, grid.FindAll(".omni-tree-grid-row").Count);
        Assert.Single(grid.FindAll(".omni-tree-retry"));
        Assert.Equal("101", grid.Find("table").GetAttribute("aria-rowcount"));
    }

    [Fact]
    public void Render_ReplacementRecordWithSameKey_RetainsSelection()
    {
        var previous = new Node("1", "First");
        var current = new Node("1", "Updated");
        var grid = RenderGrid([current], p => p.Add(g => g.SelectedItem, previous));
        Assert.Contains("Updated", grid.Find("tr[aria-selected=true]").TextContent);
    }

    [Fact]
    public async Task LoadMoreAsync_CollapseDuringSecondPage_DiscardsLateResponse()
    {
        var root = new Node("root", "Root");
        var next = new TaskCompletionSource<OmniItemsPage<Node>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observed = default;
        var grid = RenderGrid([root], p => p.Add(g => g.HasChildren, node => node == root)
            .Add(g => g.ChildrenPageSize, 1)
            .Add(g => g.ChildrenPageProvider, (_, request, token) =>
            {
                if (request.Skip == 0)
                    return ValueTask.FromResult(new OmniItemsPage<Node>([new("1", "First")], 2));
                observed = token;
                return new ValueTask<OmniItemsPage<Node>>(next.Task);
            }));
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(root));
        Task pending = Task.CompletedTask;
        await grid.InvokeAsync(() => { pending = grid.Instance.LoadMoreAsync(root); });
        await grid.InvokeAsync(() => grid.Instance.CollapseAsync(root));
        Assert.True(observed.IsCancellationRequested);
        next.SetResult(new([new("2", "Late")], 2));
        await pending.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(root));
        Assert.Equal(2, grid.Instance.VisibleRowCount);
        Assert.DoesNotContain("Late", grid.Markup);
        Assert.Single(grid.FindAll(".omni-tree-more"));
    }

    [Fact]
    public async Task SaveEditAsync_IndependentDraft_ValidatesBeforeSingleCommit()
    {
        var roots = CreateTree();
        var updates = new List<Node>();
        var error = "Required";
        var grid = RenderGrid(roots, p => p.Add(g => g.EditCopy, node => node with { })
            .Add(g => g.RowUpdated, (Node node) => updates.Add(node))
            .Add(g => g.ValidateEditAsync, (_, _) => ValueTask.FromResult<string?>(error)));
        grid.Find(".tree-edit").Click();
        Assert.Contains("Editing Raiz", grid.Markup);
        grid.Find(".tree-save").Click();
        Assert.Contains("Required", grid.Find("[role=alert]").TextContent);
        Assert.Empty(grid.FindAll("tbody [inert]"));
        Assert.Empty(updates);
        error = string.Empty;
        grid.Find(".tree-save").Click();
        Assert.NotSame(roots[0], Assert.Single(updates));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SaveEditAsync()));
        Assert.Single(updates);
    }

    [Fact]
    public async Task RequestChangeAsync_VisibleHierarchy_RejectsCycleAndAcceptsValidRequests()
    {
        var roots = CreateTree();
        var changes = new List<TreeGridChange<Node>>();
        var grid = RenderGrid(roots, p => p.Add(g => g.Children, node => node.Children)
            .Add(g => g.InitiallyExpanded, _ => true)
            .Add(g => g.ChangeRequested, (TreeGridChange<Node> change) => changes.Add(change)));
        Task<bool> Apply(TreeGridOperation operation, Node item, string? parent = null) =>
            grid.InvokeAsync(() => grid.Instance.RequestChangeAsync(new(operation, item, parent)));
        Assert.False(await Apply(TreeGridOperation.Move, roots[0], "two"));
        Assert.False(await Apply(TreeGridOperation.Insert, roots[0], "two"));
        Assert.True(await Apply(TreeGridOperation.Insert, new("new", "Added"), "root"));
        Assert.True(await Apply(TreeGridOperation.Move, roots[0].Children[0], "two"));
        Assert.True(await Apply(TreeGridOperation.Delete, roots[0].Children[1]));
        Assert.Equal(3, changes.Count);
    }

    [Fact]
    public async Task CancelEdit_PendingValidation_DisallowsReentryAndIgnoresLateSuccess()
    {
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        CancellationToken observed = default;
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.EditCopy, node => node with { })
            .Add(g => g.RowUpdated, (Node _) => { calls++; })
            .Add(g => g.ValidateEditAsync, (_, token) =>
            {
                observed = token;
                return new ValueTask<string?>(pending.Task);
            }));
        grid.Find(".tree-edit").Click();
        Task<bool> saving = Task.FromResult(false);
        await grid.InvokeAsync(() => { saving = grid.Instance.SaveEditAsync(); });
        Assert.NotEmpty(grid.FindAll("tbody [inert]"));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SaveEditAsync()));
        grid.Find(".tree-cancel").Click();
        Assert.True(observed.IsCancellationRequested);
        pending.SetResult(null);
        Assert.False(await saving);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task SelectAsync_CollapsedBranch_PropagatesAndRecomputesParent()
    {
        var roots = CreateTree();
        IReadOnlyCollection<object> keys = [];
        var grid = RenderGrid(roots, p => p.Add(g => g.Children, node => node.Children)
            .Add(g => g.Multiple, true).Add(g => g.CascadeSelection, true)
            .Add(g => g.SelectedKeysChanged, values => { keys = values; }));
        grid.Find("tbody tr").Click();
        Assert.Equal(3, keys.Count);
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(roots[0]));
        grid.FindAll("tbody tr")[1].KeyDown(" ");
        Assert.Equal("two", Assert.Single(keys));
        grid.FindAll("tbody tr")[1].Click();
        Assert.Contains("root", keys);
        Assert.Equal(3, grid.FindAll("tr[aria-selected=true]").Count);
    }

    [Fact]
    public async Task SearchAsync_LateResult_PreservesLatestPathsAndOriginalExpansion()
    {
        var roots = CreateTree();
        var old = new TaskCompletionSource<IReadOnlyList<IReadOnlyList<Node>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var grid = RenderGrid(roots, p => p
            .Add(g => g.ChangeRequested, (TreeGridChange<Node> _) => { Assert.Fail("Unexpected change"); })
            .Add(g => g.SearchProvider, (term, _) => term == "old"
            ? new ValueTask<IReadOnlyList<IReadOnlyList<Node>>>(old.Task)
            : ValueTask.FromResult<IReadOnlyList<IReadOnlyList<Node>>>([[roots[0], roots[0].Children[1]]])));
        Task first = Task.CompletedTask;
        await grid.InvokeAsync(() => { first = grid.Instance.SearchAsync("old"); });
        Assert.False(await grid.InvokeAsync(() =>
            grid.Instance.RequestChangeAsync(new(TreeGridOperation.Delete, roots[0]))));
        await grid.InvokeAsync(() => grid.Instance.SearchAsync("two"));
        old.SetResult([[roots[0], roots[0].Children[0]]]);
        await first;
        Assert.Equal(2, grid.Instance.VisibleRowCount);
        Assert.Contains("Segundo", grid.Markup);
        Assert.DoesNotContain("Primeiro", grid.Markup);
        await grid.InvokeAsync(() => grid.Instance.SearchAsync(null));
        Assert.Equal(1, grid.Instance.VisibleRowCount);
    }

    [Fact]
    public async Task SearchAsync_CyclicPath_RejectsEntireResponse()
    {
        var roots = CreateTree();
        var grid = RenderGrid(roots, p => p.Add(g => g.SearchProvider, (_, _) =>
            ValueTask.FromResult<IReadOnlyList<IReadOnlyList<Node>>>([[roots[0], roots[0]]])));
        await grid.InvokeAsync(() => grid.Instance.SearchAsync("cycle"));
        Assert.Equal(0, grid.Instance.VisibleRowCount);
        Assert.Single(grid.FindAll("[role=alert]"));
    }

    [Fact]
    public async Task GetRemoteExportTableAsync_PagedTree_ExportsCollapsedChildrenWithoutExpanding()
    {
        var roots = CreateTree();
        var grid = RenderGrid(roots);
        var token = Xunit.TestContext.Current.CancellationToken;
        ValueTask<OmniItemsPage<TreeGridExportRow<Node>>> Page(OmniItemsRequest request, CancellationToken _) =>
            ValueTask.FromResult(new OmniItemsPage<TreeGridExportRow<Node>>(
                [request.Skip == 0 ? new(roots[0], 0) : new(roots[0].Children[request.Skip - 1], 1)], 3));
        var table = await grid.Instance.GetRemoteExportTableAsync(Page, cancellationToken: token);
        Assert.Equal(4, table.Count);
        Assert.Equal(2, table[^1][0]);
        Assert.Equal("Segundo", table[^1][1]);
        Assert.Single(grid.FindAll("tbody tr"));
        using var pdf = new MemoryStream();
        await grid.Instance.ExportRemotePdfAsync(pdf, Page, new GridPdfOptions("Tree"), token);
        Assert.Contains(Convert.ToHexString("Segundo"u8), System.Text.Encoding.ASCII.GetString(pdf.ToArray()));
        using var xlsx = new MemoryStream();
        await grid.Instance.ExportRemoteXlsxAsync(xlsx, Page, token);
        xlsx.Position = 0;
        using var archive = new System.IO.Compression.ZipArchive(xlsx);
        using var reader = new StreamReader(archive.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        Assert.Contains("Segundo", await reader.ReadToEndAsync(token));
    }

    [Fact]
    public async Task ExportRemoteXlsxAsync_DuplicateAcrossPages_WritesNothing()
    {
        var roots = CreateTree();
        var grid = RenderGrid(roots);
        using var stream = new MemoryStream();
        await Assert.ThrowsAsync<InvalidOperationException>(() => grid.Instance.ExportRemoteXlsxAsync(stream,
            (_, _) => ValueTask.FromResult(new OmniItemsPage<TreeGridExportRow<Node>>([new(roots[0], 0)], 2)),
            Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(0, stream.Length);
    }

    [Fact]
    public async Task CaptureLayout_ResizeMoveFreeze_RestoresGeometryAndRejectsUnsupportedWidth()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.AllowColumnSettings, true));
        grid.Find(".tree-down").Click();
        grid.Find(".tree-widen").Click();
        grid.Find(".tree-freeze").Click();
        var layout = grid.Instance.CaptureLayout();
        Assert.Equal("Código", layout.Columns[0]);
        Assert.Equal(224, layout.Widths["Código"]);
        Assert.Equal(1, layout.FrozenColumns);
        Assert.Single(grid.FindAll("th[data-pinned]"));
        Assert.Contains("224px", grid.Find("col").GetAttribute("style"));
        var invalid = layout with { Widths = new() { ["Código"] = -1 } };
        Assert.False(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(invalid, _ => null)));
        grid.Find(".tree-freeze").Click();
        Assert.Empty(grid.FindAll("th[data-pinned]"));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(layout, _ => null)));
        Assert.Single(grid.FindAll("td[data-pinned]"));
    }

    [Fact]
    public void PreferenceKey_ValidColumns_RestoresAndPersistsOnlyPresentation()
    {
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.tree.teams")
            .SetResult("""{"columns":["Código","Nome"],"widths":{"Código":220},"frozenColumns":1}""");
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.AllowColumnSettings, true)
            .Add(g => g.PreferenceKey, "teams"));
        grid.WaitForAssertion(() => Assert.Equal("Código", grid.Find("th").TextContent));
        Assert.Single(grid.FindAll("th[data-pinned]"));
        grid.Find(".tree-widen").Click();
        var call = JSInterop.VerifyInvoke("omniBlazor.storageSet");
        Assert.Equal("omni.tree.teams", call.Arguments[0]);
        var json = Assert.IsType<string>(call.Arguments[1]);
        Assert.Contains("\"version\":1", json);
        Assert.Contains("244", json);
        Assert.DoesNotContain("Raiz", json);
    }

    [Fact]
    public void PreferenceKey_NotProvided_AvoidsStorage()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.AllowColumnSettings, true));
        grid.Find(".tree-widen").Click();
        JSInterop.VerifyNotInvoke("omniBlazor.storageGet");
        JSInterop.VerifyNotInvoke("omniBlazor.storageSet");
    }

    [Fact]
    public async Task SearchAsync_FailedBranch_ShowsRetryOnlyInOriginalTree()
    {
        var root = new Node("root", "Root");
        var grid = RenderGrid([root], p => p.Add(g => g.HasChildren, _ => true)
            .Add(g => g.ChildrenProvider, (_, _) => throw new InvalidOperationException("Offline"))
            .Add(g => g.SearchProvider, (_, _) =>
                ValueTask.FromResult<IReadOnlyList<IReadOnlyList<Node>>>([[root, new("child", "Found")]])));
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(root));
        Assert.Single(grid.FindAll(".omni-tree-grid-error-row"));
        await grid.InvokeAsync(() => grid.Instance.SearchAsync("Found"));
        Assert.Empty(grid.FindAll(".omni-tree-grid-error-row"));
        Assert.Contains("Found", grid.Markup);
        await grid.InvokeAsync(() => grid.Instance.SearchAsync(null));
        Assert.Single(grid.FindAll(".omni-tree-grid-error-row"));
    }

    [Fact]
    public void Render_VirtualCycleAndDuplicateSiblings_KeepsFirstOccurrenceOnce()
    {
        var children = new List<Node>();
        var root = new Node("r", "Root", children);
        children.AddRange([root, new("a", "First"), new("a", "Duplicate")]);
        var grid = RenderGrid([root], p => p.Add(g => g.Virtualize, true)
            .Add(g => g.Children, node => node.Children).Add(g => g.InitiallyExpanded, _ => true));
        Assert.Equal(2, grid.Instance.VisibleRowCount);
        Assert.Contains("First", grid.Markup);
        Assert.DoesNotContain("Duplicate", grid.Markup);
    }

    [Fact]
    public async Task CascadeSelection_PartialPage_DistinguishesUnknownSiblingsAndInheritsExplicitSelection()
    {
        var root = new Node("r", "Root");
        IReadOnlyCollection<object> keys = [];
        var grid = RenderGrid([root], p => p.Add(g => g.Multiple, true).Add(g => g.CascadeSelection, true)
            .Add(g => g.SelectedKeysChanged, values => { keys = values; })
            .Add(g => g.HasChildren, node => node == root)
            .Add(g => g.ChildrenPageSize, 1)
            .Add(g => g.ChildrenPageProvider, (_, request, _) =>
                ValueTask.FromResult(new OmniItemsPage<Node>([new(request.Skip.ToString(), "Child")], 2))));
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(root));
        grid.FindAll("tbody tr")[1].Click();
        Assert.Equal("0", Assert.Single(keys));
        Assert.Equal("mixed", grid.Find("[role=checkbox]").GetAttribute("aria-checked"));
        grid.Find("[role=checkbox]").Click();
        await grid.InvokeAsync(() => grid.Instance.LoadMoreAsync(root));
        Assert.Contains("1", keys);
        Assert.Equal(3, grid.FindAll("[aria-checked=true]").Count);
        grid.FindAll("tbody tr")[2].Click();
        await grid.InvokeAsync(() => grid.Instance.CollapseAsync(root));
        Assert.Equal("mixed", grid.Find("[role=checkbox]").GetAttribute("aria-checked"));
    }

    [Fact]
    public async Task ReloadAsync_ValidationPending_CancelsOldSnapshotAndKeepsNewEditor()
    {
        var roots = CreateTree();
        var pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var grid = RenderGrid(roots, p => p.Add(g => g.EditCopy, node => node with { })
            .Add(g => g.RowUpdated, (Node _) => { Assert.Fail("Stale save"); })
            .Add(g => g.ValidateEditAsync, (_, _) => new ValueTask<string?>(pending.Task)));
        grid.Find(".tree-edit").Click();
        Task<bool> saving = Task.FromResult(false);
        await grid.InvokeAsync(() => { saving = grid.Instance.SaveEditAsync(); });
        await grid.InvokeAsync(() => grid.Instance.ReloadAsync());
        Assert.True(await grid.InvokeAsync(() => grid.Instance.BeginEdit(roots[0])));
        pending.SetResult(null);
        Assert.False(await saving);
        Assert.Single(grid.FindAll(".tree-save"));
    }

    [Fact]
    public async Task RequestChangeAsync_PendingMove_RejectsConcurrentEditsAndSearch()
    {
        var roots = CreateTree();
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var grid = RenderGrid(roots, p => p.Add(g => g.EditCopy, node => node with { })
            .Add(g => g.RowUpdated, (Node _) => { })
            .Add(g => g.ChangeRequested, (TreeGridChange<Node> _) => pending.Task)
            .Add(g => g.SearchProvider, (_, _) => throw new InvalidOperationException("Unexpected query")));
        Task<bool> moving = Task.FromResult(false);
        await grid.InvokeAsync(() => { moving = grid.Instance.RequestChangeAsync(new(TreeGridOperation.Move, roots[0])); });
        Assert.False(await grid.InvokeAsync(() => grid.Instance.BeginEdit(roots[0])));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.RequestChangeAsync(new(TreeGridOperation.Delete, roots[0]))));
        await grid.InvokeAsync(() => grid.Instance.SearchAsync("r"));
        Assert.Empty(grid.FindAll("[role=alert]"));
        pending.SetResult();
        Assert.True(await moving);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.BeginEdit(roots[0])));
    }

    [Fact]
    public async Task ReadRemoteRowsAsync_EarlyStop_DoesNotRequestNextPage()
    {
        var grid = RenderGrid(CreateTree());
        int calls = 0;
        var token = Xunit.TestContext.Current.CancellationToken;
        await using var rows = grid.Instance.ReadRemoteRowsAsync((_, _) =>
        {
            calls++;
            return ValueTask.FromResult(new OmniItemsPage<TreeGridExportRow<Node>>([new(new("a", "First"), 0)], 2));
        }, 1, cancellationToken: token).GetAsyncEnumerator(token);
        Assert.True(await rows.MoveNextAsync());
        Assert.Equal(0, calls);
        Assert.True(await rows.MoveNextAsync());
        Assert.Equal("First", rows.Current[1]);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task ExportRemoteCsvAsync_MultiplePages_EscapesTextAndLeavesStreamOpen()
    {
        var grid = RenderGrid(CreateTree());
        using var stream = new MemoryStream();
        await grid.Instance.ExportRemoteCsvAsync(stream, (request, _) => ValueTask.FromResult(
            new OmniItemsPage<TreeGridExportRow<Node>>(
                [new(new(request.Skip.ToString(), request.Skip == 0 ? "=1" : "a,b"), request.Skip)], 2)),
            1, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        Assert.True(stream.CanWrite);
        var csv = System.Text.Encoding.UTF8.GetString(stream.ToArray());
        Assert.Contains("1,'=1,0", csv);
        Assert.Contains("2,\"a,b\",1", csv);
    }

    [Fact]
    public async Task ApplyTreeColumnGesture_ResizeAndReorder_ClampsAndRejectsUnknownTitles()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.AllowColumnSettings, true));
        await grid.InvokeAsync(() => grid.Instance.ApplyTreeColumnGesture("Nome", null, 4000));
        Assert.Equal(1200, grid.Instance.CaptureLayout().Widths["Nome"]);
        await grid.InvokeAsync(() => grid.Instance.ApplyTreeColumnGesture("Nome", null, -1));
        await grid.InvokeAsync(() => grid.Instance.ApplyTreeColumnGesture("Nome", "Código", 0));
        await grid.InvokeAsync(() => grid.Instance.ApplyTreeColumnGesture("Invalid", null, 120));
        var layout = grid.Instance.CaptureLayout();
        Assert.Equal(96, Assert.Single(layout.Widths).Value);
        Assert.Equal("Código", layout.Columns[0]);
    }

    [Fact]
    public async Task DropTreeRowAsync_ChangedViewOrDeniedParent_DoesNotMoveWrongRow()
    {
        var roots = CreateTree();
        var moves = new List<TreeGridChange<Node>>();
        var grid = RenderGrid(roots, p => p.Add(g => g.AllowRowDrop, true)
            .Add(g => g.Children, node => node.Children).Add(g => g.InitiallyExpanded, _ => true)
            .Add(g => g.CanReparent, (_, parent) => parent.Id == "two")
            .Add(g => g.ChangeRequested, (TreeGridChange<Node> change) => moves.Add(change)));
        long version = long.Parse(grid.Find("tbody tr").GetAttribute("data-tree-version")!);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.DropTreeRowAsync(0, 2, version)));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.DropTreeRowAsync(2, 1, version)));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.DropTreeRowAsync(1, 2, version)));
        await grid.InvokeAsync(() => grid.Instance.CollapseAsync(roots[0]));
        await grid.InvokeAsync(() => grid.Instance.ExpandAsync(roots[0]));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.DropTreeRowAsync(1, 2, version)));
        version = long.Parse(grid.Find("tbody tr").GetAttribute("data-tree-version")!);
        grid.Render(p => p.Add(g => g.ExpandedKeys, Array.Empty<object>()));
        grid.Render(p => p.Add(g => g.ExpandedKeys, new object[] { "root" }));
        Assert.Equal(3, grid.Instance.VisibleRowCount);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.DropTreeRowAsync(1, 2, version)));
        Assert.Equal("two", Assert.Single(moves).ParentKey);
    }

    [Fact]
    public async Task ApplyLayoutAsync_UnknownVersion_RejectsAtomicallyAndAcceptsLegacy()
    {
        var grid = RenderGrid(CreateTree());
        var initial = grid.Instance.CaptureLayout();
        Assert.Equal(TreeGridLayout.CurrentVersion, initial.Version);
        var future = initial with { Version = initial.Version + 1, Columns = ["Código", "Nome"] };
        Assert.False(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(future, _ => null)));
        Assert.Equal("Nome", grid.Find("th").TextContent);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(future with { Version = 0 }, _ => null)));
        Assert.Equal("Código", grid.Find("th").TextContent);
    }

    [Fact]
    public void PreferenceKey_FutureSchema_IgnoresIncompatiblePreferences()
    {
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.tree.next")
            .SetResult("""{"version":99,"columns":["Código","Nome"]}""");
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.PreferenceKey, "next"));
        Assert.Equal("Nome", grid.Find("th").TextContent);
        JSInterop.VerifyNotInvoke("omniBlazor.storageSet");
    }

    [Fact]
    public void CascadeSelection_DeclaredLeaves_DoesNotReadTheirChildren()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.Multiple, true)
            .Add(g => g.CascadeSelection, true).Add(g => g.InitiallyExpanded, _ => true)
            .Add(g => g.HasChildren, node => node.Id == "root")
            .Add(g => g.Children, node => node.Id == "root" ? node.Children :
                throw new InvalidOperationException("Leaf cannot be enumerated")));
        grid.FindAll("tbody tr")[1].Click();
        Assert.Single(grid.FindAll("[aria-checked=mixed]"));
        grid.Find("tbody tr").Click();
        Assert.Equal(3, grid.FindAll("[aria-checked=true]").Count);
    }

    [Fact]
    public async Task GetSummary_NullParentAndSignedValues_IncludesOnlyExpandedBranch()
    {
        var roots = CreateTree();
        var grid = RenderGrid(roots, p => p.Add(g => g.Children, x => x.Children)
            .Add(g => g.InitiallyExpanded, _ => true)
            .Add(g => g.Measure, x => x.Id == "one" ? 4.50m : x.Id == "two" ? -1m : null));
        var summary = grid.Instance.GetSummary("root");
        Assert.Equal(new TreeGridSummary(2, 3.50m, -1m, 4.50m), summary);
        Assert.Equal(1.75m, summary.Average);
        await grid.InvokeAsync(() => grid.Instance.CollapseAsync(roots[0]));
        Assert.Null(grid.Instance.GetSummary().Average);
    }

    [Fact]
    public void GrandTotalTemplate_VirtualWindow_UsesAllBranchesOnce()
    {
        var grid = RenderGrid(Enumerable.Range(0, 35).Select(i => new Node(i.ToString(), "Branch",
            [new Node($"c{i}", "Child")])).ToArray(), p => p.Add(g => g.Children, x => x.Children)
            .Add(g => g.InitiallyExpanded, _ => true).Add(g => g.Virtualize, true)
            .Add(g => g.Measure, x => x.Name == "Child" ? 2m : null)
            .Add(g => g.SubtotalTemplate, value => builder => builder.AddContent(0, value.Sum))
            .Add(g => g.GrandTotalTemplate, value => builder => builder.AddContent(0, value.Sum)));
        Assert.Equal("2", grid.Find(".tree-subtotal").TextContent);
        Assert.Equal("70", grid.Find(".tree-total").TextContent);
    }

    [Fact]
    public async Task SetColumnFilters_CombinedRules_PreservesAncestorAndRestoresExpansion()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.Children, x => x.Children));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SetColumnFilters(
            new FilterDescriptor("Nome", FilterOperator.StartsWith, "seg"),
            new FilterDescriptor("Código", FilterOperator.Equals, null) { Values = ["two"] })));
        Assert.Equal(2, grid.Instance.VisibleRowCount);
        Assert.Contains("Raiz", grid.Markup);
        Assert.Contains("Segundo", grid.Markup);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SetColumnFilters(
            new FilterDescriptor("Invalid", FilterOperator.Contains, "a"))));
        Assert.Equal(2, grid.Instance.VisibleRowCount);
        await grid.InvokeAsync(() => grid.Instance.SetColumnFilters());
        Assert.Equal(1, grid.Instance.VisibleRowCount);
    }

    [Fact]
    public async Task SetSorts_SecondaryDescending_PersistsPriorityAndRejectsDuplicates()
    {
        var grid = RenderGrid([new("a", "Same"), new("b", "Same"), new("z", "Alpha")],
            p => p.Add(g => g.PreferenceKey, "sorted"));
        SortDescriptor first = new("Nome", SortDirection.Ascending);
        SortDescriptor second = new("Código", SortDirection.Descending);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SetSorts(first, second)));
        Assert.Equal("b", grid.FindAll("tbody tr")[1].QuerySelectorAll("td")[1].TextContent.Trim());
        var saved = grid.Instance.CaptureLayout();
        Assert.Equal(new[] { first, second }, saved.Sorts);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SetSorts(first, first)));
        Assert.Contains("sorts", Assert.IsType<string>(JSInterop.VerifyInvoke("omniBlazor.storageSet").Arguments[1]));
        await grid.InvokeAsync(() => grid.Instance.SetSorts());
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(saved, _ => null)));
        Assert.Contains("Alpha", grid.Find("tbody tr").TextContent);
    }

    [Fact]
    public async Task GroupByColumn_EqualKeysInDifferentBranches_CountsOnlySiblings()
    {
        var grid = RenderGrid([new("a", "A", [new("1", "X"), new("2", "X")]),
            new("b", "B", [new("3", "X")])], p => p.Add(g => g.Children, x => x.Children)
                .Add(g => g.InitiallyExpanded, _ => true));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.GroupByColumn("Nome")));
        Assert.Equal(new[] { "A (1)", "X (2)", "B (1)", "X (1)" },
            grid.FindAll(".tree-group-label").Select(x => x.TextContent.Trim()));
        await grid.InvokeAsync(() => grid.Instance.GroupByColumn(null));
        Assert.Empty(grid.FindAll(".tree-group-label"));
    }

    [Fact]
    public async Task CommitBatchAsync_TwoRows_RejectsReentryAndDispatchesOnce()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new List<IReadOnlyList<Node>>();
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.Children, x => x.Children)
            .Add(g => g.InitiallyExpanded, _ => true).Add(g => g.EditCopy, x => x with { })
            .Add(g => g.BatchUpdated, (IReadOnlyList<Node> changes) =>
            {
                calls.Add(changes);
                return gate.Task;
            }));
        foreach (int index in new[] { 1, 2 })
        {
            grid.FindAll(".tree-edit")[index].Click();
            grid.Find(".tree-save").Click();
        }
        Assert.Empty(calls);
        Task<bool> commit = Task.FromResult(false);
        await grid.InvokeAsync(() => { commit = grid.Instance.CommitBatchAsync(); });
        Assert.False(await grid.InvokeAsync(() => grid.Instance.CommitBatchAsync()));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.UndoEdit()));
        gate.SetResult();
        Assert.True(await commit);
        Assert.Equal(2, Assert.Single(calls).Count);
        Assert.Equal(0, grid.Instance.PendingCount);
    }

    [Fact]
    public async Task UndoEdit_NewEditAfterUndo_ClearsRedoAndSupportsDiscard()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.EditCopy, x => x with { })
            .Add(g => g.BatchUpdated, (IReadOnlyList<Node> _) => { Assert.Fail("Unexpected commit"); }));
        grid.Find(".tree-edit").Click();
        grid.Find(".tree-save").Click();
        grid.Find(".tree-undo").Click();
        Assert.Equal(0, grid.Instance.PendingCount);
        grid.Find(".tree-redo").Click();
        Assert.Equal(1, grid.Instance.PendingCount);
        grid.Find(".tree-undo").Click();
        grid.Find(".tree-edit").Click();
        grid.Find(".tree-save").Click();
        Assert.False(await grid.InvokeAsync(() => grid.Instance.RedoEdit()));
        grid.Find(".tree-discard").Click();
        Assert.Equal(0, grid.Instance.PendingCount);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.UndoEdit()));
    }

    [Fact]
    public async Task ExportStreamingXlsxAsync_TwoPages_WritesBeforeNextReadAndPreservesLiteralText()
    {
        var grid = RenderGrid(CreateTree());
        using var output = new MemoryStream();
        ValueTask<OmniItemsPage<TreeGridExportRow<Node>>> Page(OmniItemsRequest request, CancellationToken token)
        {
            if (request.Skip == 1) Assert.True(output.Length > 0);
            return ValueTask.FromResult(new OmniItemsPage<TreeGridExportRow<Node>>(
                [new(new(request.Skip.ToString(), request.Skip == 0 ? "=A1" : "A & B"), request.Skip)], 2));
        }
        await grid.Instance.ExportStreamingXlsxAsync(output, Page, 1, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        output.Position = 0;
        var workbook = WorkbookExchange.ReadXlsx(output);
        Assert.Single(workbook.Sheets);
        output.Position = 0;
        using var zip = new System.IO.Compression.ZipArchive(output);
        using var xml = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var sheet = System.Xml.Linq.XDocument.Load(xml);
        var ns = sheet.Root!.Name.Namespace;
        Assert.Equal(3, sheet.Descendants(ns + "row").Count());
        Assert.Empty(sheet.Descendants(ns + "f"));
        Assert.Contains("=A1", sheet.Root.Value);
        Assert.Contains("A & B", sheet.Root.Value);
    }

    [Fact]
    public async Task ExportHierarchyPdfAsync_NestedBranches_ClosesEachLevelWithoutDoubleCounting()
    {
        var grid = RenderGrid([new("r", "Root", [new("p", "Parent", [new("x", "X")]), new("y", "Y")])],
            p => p.Add(g => g.Children, node => node.Children).Add(g => g.InitiallyExpanded, _ => true)
                .Add(g => g.Measure, node => node.Id == "x" ? 3m : node.Id == "y" ? 7m : null));
        var table = grid.Instance.GetSummaryExportTable("Amount", "Subtotal", "Total",
            cancellationToken: Xunit.TestContext.Current.CancellationToken);
        Assert.Equal("Subtotal 2", table[4][0]);
        Assert.Equal(3m, table[4][^1]);
        Assert.Equal("Subtotal 1", table[6][0]);
        Assert.Equal(10m, table[6][^1]);
        Assert.Equal(10m, table[^1][^1]);
        using var stream = new MemoryStream();
        await grid.Instance.ExportHierarchyPdfAsync(stream, new GridPdfOptions("Tree"), "Amount",
            Xunit.TestContext.Current.CancellationToken);
        var pdf = System.Text.Encoding.ASCII.GetString(stream.ToArray());
        Assert.Contains(Convert.ToHexString("Subtotal 2"u8), pdf);
        Assert.Contains(Convert.ToHexString("Total"u8), pdf);
    }

    [Fact]
    public async Task SetColumnFilters_DecimalRange_PreservesCentDifferencesAndRejectsIncompleteBounds()
    {
        const decimal amount = 9999999999999999.01m;
        var grid = Render<OmniTreeGrid<decimal>>(p => p.Add(g => g.Items, new[] { amount, amount + .01m })
            .Add(g => g.Columns, (RenderFragment)(builder =>
            {
                builder.OpenComponent<OmniTreeGridColumn<decimal>>(0);
                builder.AddAttribute(1, nameof(OmniTreeGridColumn<decimal>.Title), "Amount");
                builder.AddAttribute(2, nameof(OmniTreeGridColumn<decimal>.Property), (Func<decimal, object>)(item => item));
                builder.CloseComponent();
            })));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SetColumnFilters(
            new FilterDescriptor("Amount", FilterOperator.Between, amount, amount))));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SetColumnFilters(
            new FilterDescriptor("Amount", FilterOperator.Between, amount))));
        Assert.Equal(1, grid.Instance.VisibleRowCount);
        Assert.Equal(amount, grid.Instance.GetExportTable(cancellationToken: Xunit.TestContext.Current.CancellationToken)[1][1]);
    }

    [Fact]
    public async Task CommitBatchAsync_FailedPersistence_RetainsEditsForRetry()
    {
        int attempts = 0;
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.EditCopy, item => item with { })
            .Add(g => g.BatchUpdated, (IReadOnlyList<Node> items) =>
            {
                Assert.Single(items);
                if (++attempts == 1) throw new InvalidOperationException("Unavailable");
            }));
        grid.Find(".tree-edit").Click();
        grid.Find(".tree-save").Click();
        await Assert.ThrowsAsync<InvalidOperationException>(() => grid.InvokeAsync(() => grid.Instance.CommitBatchAsync()));
        Assert.Equal(1, grid.Instance.PendingCount);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.CommitBatchAsync()));
        Assert.Equal(0, grid.Instance.PendingCount);
    }

    [Fact]
    public async Task ExportStreamingXlsxAsync_CancelledPage_DoesNotFetchAgainOrCloseStream()
    {
        var grid = RenderGrid(CreateTree());
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Xunit.TestContext.Current.CancellationToken);
        using var output = new MemoryStream();
        int calls = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => grid.Instance.ExportStreamingXlsxAsync(output,
            (_, _) =>
            {
                calls++;
                cancellation.Cancel();
                return ValueTask.FromResult(new OmniItemsPage<TreeGridExportRow<Node>>([new(new("x", "X"), 0)], 2));
            }, cancellationToken: cancellation.Token));
        Assert.Equal(1, calls);
        Assert.True(output.CanWrite);
    }

    [Fact]
    public async Task ApplyLayoutAsync_LocalizedHeaders_UsesStableIdentifiersForSortAndSize()
    {
        RenderFragment Field(string title) => builder =>
        {
            builder.OpenComponent<OmniTreeGridColumn<Node>>(0);
            builder.AddAttribute(1, "Title", title);
            builder.AddAttribute(2, "ColumnId", "name");
            builder.AddAttribute(3, "TextSelector", (Func<Node, string>)(item => item.Name));
            builder.CloseComponent();
        };
        var grid = Render<OmniTreeGrid<Node>>(p => p.Add(g => g.Items, CreateTree()).Add(g => g.KeySelector, x => x.Id)
            .Add(g => g.Columns, Field("Nome")).Add(g => g.AllowColumnSettings, true));
        grid.Find(".tree-widen").Click();
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SetSorts(new SortDescriptor("name", SortDirection.Ascending))));
        var saved = grid.Instance.CaptureLayout();
        Assert.Equal("name", Assert.Single(saved.Columns));
        var localized = Render<OmniTreeGrid<Node>>(p => p.Add(g => g.Items, CreateTree()).Add(g => g.KeySelector, x => x.Id)
            .Add(g => g.Columns, Field("Name")));
        Assert.True(await localized.InvokeAsync(() => localized.Instance.ApplyLayoutAsync(saved, _ => null)));
        Assert.Equal(224, localized.Instance.CaptureLayout().Widths["name"]);
        Assert.Equal("Name", localized.Instance.GetExportTable(cancellationToken: Xunit.TestContext.Current.CancellationToken)[0][1]);
    }

    [Fact]
    public async Task SetFilterGroups_OrWithinColumnAndAcrossFields_PreservesParentsAndRejectsMixedFields()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.Children, x => x.Children));
        var names = new TreeGridFilterGroup(FilterLogic.Or,
            [new("Nome", FilterOperator.StartsWith, "pri"), new("Nome", FilterOperator.EndsWith, "ndo")]);
        var code = new TreeGridFilterGroup(FilterLogic.And, [new("Código", FilterOperator.Equals, "two")]);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SetFilterGroups(FilterLogic.And, names, code)));
        Assert.Equal(2, grid.Instance.VisibleRowCount);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SetFilterGroups(FilterLogic.Or, names, code)));
        Assert.Equal(3, grid.Instance.VisibleRowCount);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SetFilterGroups(FilterLogic.Or,
            new TreeGridFilterGroup(FilterLogic.And, [names.Rules[0], code.Rules[0]]))));
        Assert.Equal(3, grid.Instance.VisibleRowCount);
    }

    [Fact]
    public async Task GroupByColumns_NestedSameLabels_CollapsesOnlyChosenParentAndRestoresIndexes()
    {
        var grid = RenderGrid([new("a", "A", [new("1", "X"), new("2", "X")]),
            new("b", "B", [new("3", "X")])], p => p.Add(g => g.Children, x => x.Children)
                .Add(g => g.InitiallyExpanded, _ => true).Add(g => g.Virtualize, true));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.GroupByColumns("Nome", "Código")));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.GroupByColumns("Nome", "Nome")));
        var groups = grid.FindAll(".tree-group-label");
        Assert.Contains(groups, g => g.TextContent.Contains("X / 2"));
        groups.First(g => g.TextContent.Contains("X (2)")).Click();
        Assert.Equal(3, grid.Instance.VisibleRowCount);
        Assert.Contains("X (1)", grid.Markup);
        Assert.Equal("2", grid.FindAll("tr[data-tree-index]")[2].GetAttribute("data-tree-index"));
        grid.Find(".tree-expand-group").Click();
        Assert.Equal(5, grid.Instance.VisibleRowCount);
    }

    [Fact]
    public void FilterType_AnalysisPanel_RendersTypedEditorsAndSecondCondition()
    {
        var grid = Render<OmniTreeGrid<Node>>(p => p.Add(g => g.Items, CreateTree()).Add(g => g.AllowAnalysis, true)
            .Add(g => g.Columns, (RenderFragment)(builder =>
            {
                foreach (var type in Enum.GetValues<ColumnFilterType>())
                {
                    builder.OpenComponent<OmniTreeGridColumn<Node>>(0);
                    builder.AddAttribute(1, "Title", type.ToString());
                    builder.AddAttribute(2, "TextSelector", (Func<Node, string>)(node => node.Name));
                    builder.AddAttribute(3, "FilterType", type);
                    builder.CloseComponent();
                }
            })));
        Assert.Single(grid.FindComponents<OmniNumeric<decimal?>>());
        Assert.Single(grid.FindComponents<OmniDatePicker<DateTime?>>());
        Assert.Equal(2, grid.FindComponents<OmniSelect<object>>().Count);
        grid.Find(".tree-add-rule").Click();
        Assert.Single(grid.FindComponents<OmniSelect<FilterLogic>>());
        grid.Find(".tree-remove-rule").Click();
        Assert.Empty(grid.FindComponents<OmniSelect<FilterLogic>>());
    }

    [Fact]
    public async Task SummaryProvider_OutOfOrderQueries_UsesFullLatestTotalWithoutLoadingChildren()
    {
        var pending = new TaskCompletionSource<TreeGridSummary>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = new List<TreeGridQuery>();
        CancellationToken original = default;
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.SummaryProvider, (query, token) =>
        {
            requests.Add(query);
            if (query.Filters.Count != 0) return ValueTask.FromResult(new TreeGridSummary(1000, 5000, 5, 5));
            original = token;
            return new ValueTask<TreeGridSummary>(pending.Task);
        }).Add(g => g.GrandTotalTemplate, value => builder => builder.AddContent(0, value.Sum)));
        grid.WaitForAssertion(() => Assert.NotEmpty(requests));
        await grid.InvokeAsync(() => grid.Instance.SetColumnFilters(new FilterDescriptor("Nome", FilterOperator.Contains, "Raiz")));
        grid.WaitForAssertion(() => Assert.Equal("5000", grid.Find(".tree-total").TextContent.Trim()));
        Assert.True(original.IsCancellationRequested);
        pending.SetResult(new TreeGridSummary(1, 1, 1, 1));
        await grid.InvokeAsync(() => { });
        Assert.Equal(1000, grid.Instance.RemoteSummary?.Count);
        Assert.Equal(1, grid.Instance.VisibleRowCount);
        Assert.Equal("Nome", requests[^1].Filters[0].Rules[0].Property);
    }

    [Fact]
    public async Task CommitBatchAsync_ConflictAfterRedo_UsesOriginalRevisionAndPreservesChanges()
    {
        int revision = 7;
        int saved = 0;
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.EditCopy, item => item with { })
            .Add(g => g.VersionSelector, _ => revision)
            .Add(g => g.CheckVersionsAsync, (versions, _) =>
            {
                Assert.Equal(7, versions["root"]);
                return ValueTask.FromResult<IReadOnlyCollection<object>>(["root"]);
            })
            .Add(g => g.BatchUpdated, (IReadOnlyList<Node> _) => { saved++; }));
        grid.Find(".tree-edit").Click();
        revision++;
        grid.Find(".tree-save").Click();
        grid.Find(".tree-undo").Click();
        grid.Find(".tree-redo").Click();
        Assert.False(await grid.InvokeAsync(() => grid.Instance.CommitBatchAsync()));
        Assert.Equal(0, saved);
        Assert.Single(grid.FindAll("tr[data-conflict=true]"));
        Assert.Equal(1, grid.Instance.PendingCount);
        grid.Find(".tree-discard").Click();
        Assert.Empty(grid.Instance.ConflictingKeys);
    }

    [Fact]
    public async Task CommitBatchAsync_CrossRowValidation_CanRetryAndCancelLateSuccess()
    {
        var gate = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        bool retry = false;
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.Children, node => node.Children)
            .Add(g => g.InitiallyExpanded, _ => true).Add(g => g.EditCopy, item => item with { })
            .Add(g => g.ValidateBatchAsync, (rows, _) => retry ? new ValueTask<string?>(gate.Task) :
                ValueTask.FromResult<string?>(rows.Count > 1 ? "Over budget" : null))
            .Add(g => g.BatchUpdated, (IReadOnlyList<Node> _) => { Assert.Fail("Unexpected write"); }));
        foreach (int i in new[] { 1, 2 })
        {
            grid.FindAll(".tree-edit")[i].Click();
            grid.Find(".tree-save").Click();
        }
        Assert.False(await grid.InvokeAsync(() => grid.Instance.CommitBatchAsync()));
        Assert.Contains("Over budget", grid.Markup);
        retry = true;
        Task<bool> saving = Task.FromResult(false);
        await grid.InvokeAsync(() => { saving = grid.Instance.CommitBatchAsync(); });
        Assert.False(await grid.InvokeAsync(() => grid.Instance.UndoEdit()));
        await grid.InvokeAsync(() => grid.Instance.CancelBatch());
        gate.SetResult(null);
        Assert.False(await saving);
        Assert.Equal(0, grid.Instance.PendingCount);
    }

    [Fact]
    public async Task SaveViewAsync_StoredPresentation_ExcludesRecordsAndRestoresGrouping()
    {
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.treeViews.teams").SetResult(null);
        JSInterop.Setup<bool>("omniBlazor.storageSet", invocation => invocation.Arguments[0]?.ToString() == "omni.treeViews.teams")
            .SetResult(true);
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.AllowSavedViews, true).Add(g => g.PreferenceKey, "teams"));
        await grid.InvokeAsync(() => grid.Instance.GroupByColumn("Nome"));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SaveViewAsync("Equipe")));
        var json = Assert.IsType<string>(JSInterop.VerifyInvoke("omniBlazor.storageSet").Arguments[1]);
        Assert.DoesNotContain("Raiz", json);
        Assert.Contains("groupColumns", json);
        await grid.InvokeAsync(() => grid.Instance.GroupByColumn(null));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyView("equipe")));
        Assert.Single(grid.FindAll(".tree-group-label"));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.DeleteViewAsync("Equipe")));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.ApplyView("Equipe")));
    }

    [Fact]
    public async Task SaveViewAsync_UnavailableStorage_DoesNotShowUnpersistedView()
    {
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.AllowSavedViews, true).Add(g => g.PreferenceKey, "blocked"));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SaveViewAsync("Not saved")));
        Assert.Empty(grid.FindAll(".tree-view-apply"));
    }

    [Fact]
    public async Task SummaryProvider_DisposeDuringRefresh_CancelsAndDiscardsLateResult()
    {
        var pending = new TaskCompletionSource<TreeGridSummary>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observed = default;
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.SummaryProvider, (_, token) =>
        {
            observed = token;
            return new ValueTask<TreeGridSummary>(pending.Task);
        }));
        grid.WaitForAssertion(() => Assert.True(observed.CanBeCanceled));
        var instance = grid.Instance;
        await grid.InvokeAsync(() => instance.Dispose());
        Assert.True(observed.IsCancellationRequested);
        pending.SetResult(new TreeGridSummary(1, 1, 1, 1));
        Assert.Null(instance.RemoteSummary);
    }

    [Fact]
    public async Task ApplyView_ChangingPreferenceKey_IsolatesNamedGroups()
    {
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.treeViews.user1")
            .SetResult("""{"Test":{"columns":["Código","Nome"],"groupColumns":["Nome"],"widths":{}}}""");
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.AllowSavedViews, true).Add(g => g.PreferenceKey, "user1"));
        grid.WaitForAssertion(() => Assert.Single(grid.FindAll(".tree-view-apply")));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyView("Test")));
        Assert.Single(grid.FindAll(".tree-group-label"));
        grid.Render(p => p.Add(g => g.PreferenceKey, "user2"));
        Assert.Empty(grid.FindAll(".tree-view-apply"));
        Assert.Empty(grid.FindAll(".tree-group-label"));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.ApplyView("Test")));
    }

    [Fact]
    public async Task GroupByColumns_ManySiblings_EvaluatesSelectorsLinearly()
    {
        int calls = 0;
        var grid = Render<OmniTreeGrid<int>>(p => p.Add(g => g.Items, Enumerable.Range(0, 500).Reverse())
            .Add(g => g.Virtualize, true).Add(g => g.Columns, (RenderFragment)(builder =>
            {
                builder.OpenComponent<OmniTreeGridColumn<int>>(0);
                builder.AddAttribute(1, "Title", "Group");
                builder.AddAttribute(2, "TextSelector", (Func<int, string>)(i => { calls++; return (i % 3).ToString(); }));
                builder.CloseComponent();
            })));
        calls = 0;
        Assert.True(await grid.InvokeAsync(() => grid.Instance.GroupByColumns("Group")));
        Assert.InRange(calls, 500, 1100);
        Assert.Equal(500, grid.Instance.VisibleRowCount);
    }

    [Fact]
    public async Task QueryProvider_PagedRootsAndChildren_PreservesServerAncestorsAndExportSnapshot()
    {
        var requests = new List<TreeGridPageRequest>();
        var grid = Render<OmniTreeGrid<Node>>(p => p.Add(g => g.Columns, Columns()).Add(g => g.KeySelector, x => x.Id)
            .Add(g => g.ChildrenPageSize, 1).Add(g => g.HasChildren, x => x.Id == "r0")
            .Add(g => g.QueryProvider, (request, token) =>
            {
                requests.Add(request);
                string id = (request.ParentKey is null ? "r" : "c") + request.Skip;
                return ValueTask.FromResult(new OmniItemsPage<Node>([new(id, id)], 2));
            }));
        await grid.InvokeAsync(() => grid.Instance.SearchAsync("child"));
        await grid.InvokeAsync(() => grid.Instance.SetSorts(new SortDescriptor("Nome", SortDirection.Descending)));
        await grid.InvokeAsync(() => grid.Instance.SetColumnFilters(new FilterDescriptor("Nome", FilterOperator.Contains, "c")));
        grid.WaitForAssertion(() => Assert.Single(requests.Last().Query.Filters));
        grid.Find(".omni-tree-grid-toggle").Click();
        grid.WaitForAssertion(() => Assert.Single(grid.FindAll(".omni-tree-more")));
        grid.Find(".omni-tree-more").Click();
        grid.Find(".tree-more-roots").Click();
        grid.WaitForAssertion(() => Assert.Equal(4, grid.Instance.VisibleRowCount));
        Assert.Contains(requests, r => Equals(r.ParentKey, "r0") && r.Skip == 1 && r.Take == 1 && r.Query.Sorts.Count == 1);
        var export = grid.Instance.BindExport((request, token) =>
        {
            requests.Add(request);
            return ValueTask.FromResult(new OmniItemsPage<TreeGridExportRow<Node>>([], 0));
        });
        await grid.InvokeAsync(() => grid.Instance.SearchAsync("new"));
        await export(new(null, 0, 10), Xunit.TestContext.Current.CancellationToken);
        Assert.True(requests.Last().Export);
        Assert.Equal("child", requests.Last().Query.Search);
    }

    [Fact]
    public async Task QueryProvider_LatePageAndDuplicateRoot_RejectsStaleAndInvalidRows()
    {
        var gate = new TaskCompletionSource<OmniItemsPage<Node>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken stale = default;
        var grid = Render<OmniTreeGrid<Node>>(p => p.Add(g => g.Columns, Columns()).Add(g => g.KeySelector, x => x.Id)
            .Add(g => g.QueryProvider, (request, token) =>
            {
                if (request.Query.Search is null)
                {
                    stale = token;
                    return new ValueTask<OmniItemsPage<Node>>(gate.Task);
                }
                return ValueTask.FromResult(new OmniItemsPage<Node>([new("1", "current")], 2));
            }));
        await grid.InvokeAsync(() => grid.Instance.SearchAsync("current"));
        Assert.True(stale.IsCancellationRequested);
        gate.SetResult(new([new("2", "stale")], 1));
        await grid.InvokeAsync(() => grid.Instance.LoadMoreRootsAsync());
        Assert.Single(grid.FindAll("[role=alert]"));
        Assert.Equal(1, grid.Instance.VisibleRowCount);
        Assert.Contains("current", grid.Find("tbody").TextContent);
    }

    [Fact]
    public async Task SubtotalProvider_UnloadedRows_ShowsRemoteBranchAndGroupTotals()
    {
        var grid = RenderGrid(CreateTree(), p => p
            .Add(g => g.SubtotalTemplate, total => builder => builder.AddContent(0, total.Count))
            .Add(g => g.SubtotalProvider, (_, _) =>
                ValueTask.FromResult<IReadOnlyDictionary<TreeGridSubtotalKey, TreeGridSummary>>(
                    new Dictionary<TreeGridSubtotalKey, TreeGridSummary>
                    {
                        [new("root")] = new(50, 50, 1, 1),
                        [new("root", "Nome")] = new(70, 70, 1, 1)
                    })));
        await grid.InvokeAsync(() => grid.Instance.GroupByColumn("Nome"));
        grid.WaitForAssertion(() => Assert.Equal("70", grid.Find(".tree-group-total").TextContent));
        Assert.Equal("50", grid.Find(".tree-subtotal").TextContent);
    }

    [Fact]
    public async Task ResolveConflict_FieldChoice_RebasesOnCurrentVersion()
    {
        int writes = 0;
        RenderFragment columns = builder =>
        {
            builder.OpenComponent<OmniTreeGridColumn<Node>>(0);
            builder.AddAttribute(1, "Title", "Name");
            builder.AddAttribute(2, "Property", (Func<Node, object>)(node => node.Name));
            builder.AddAttribute(3, "MergeField", (Func<Node, Node, Node>)((row, local) => row with { Name = local.Name }));
            builder.CloseComponent();
        };
        var grid = Render<OmniTreeGrid<Node>>(p => p.Add(g => g.Items, CreateTree()).Add(g => g.Columns, columns)
            .Add(g => g.KeySelector, node => node.Id).Add(g => g.EditCopy, node => node with { })
            .Add(g => g.VersionSelector, node => node.Name)
            .Add(g => g.CommitProvider, (request, token) =>
            {
                if (++writes == 1) return ValueTask.FromResult(new TreeGridCommitResult<Node>(
                    TreeGridCommitStatus.Conflict, Conflicts: [new("root", "remote")]));
                Assert.Equal("remote", request.Versions["root"]);
                Assert.Equal("Raiz", request.Items.Single().Name);
                return ValueTask.FromResult(new TreeGridCommitResult<Node>(TreeGridCommitStatus.Committed));
            }));
        grid.Find(".tree-edit").Click();
        grid.Find(".tree-save").Click();
        grid.Find(".tree-commit").Click();
        Assert.Contains("remote", grid.Find(".tree-resolution").TextContent);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.CommitBatchAsync()));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ResolveConflict("root", "Name")));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.CommitBatchAsync()));
        Assert.Equal(2, writes);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.BeginEdit(CreateTree()[0])));
    }

    [Fact]
    public async Task CommitProvider_LostReply_BlocksRetryUntilReconciled()
    {
        Guid id = default;
        int writes = 0;
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.EditCopy, x => x with { })
            .Add(g => g.CommitProvider, (request, token) =>
            {
                writes++;
                id = request.OperationId;
                throw new IOException();
            }));
        grid.Find(".tree-edit").Click();
        grid.Find(".tree-save").Click();
        grid.Find(".tree-commit").Click();
        Assert.Equal(id, grid.Instance.UnconfirmedOperation);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.CommitBatchAsync()));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.ReconcileBatch(Guid.NewGuid(), true)));
        Assert.Equal(1, writes);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ReconcileBatch(id, true)));
        Assert.Equal(0, grid.Instance.PendingCount);
    }

    [Fact]
    public async Task CommitProvider_FieldFailure_ReopensBranchAndDescribesCell()
    {
        var roots = CreateTree();
        var grid = RenderGrid(roots, p => p.Add(g => g.Children, x => x.Children)
            .Add(g => g.InitiallyExpanded, x => x.Id == "root").Add(g => g.EditCopy, x => x with { })
            .Add(g => g.CommitProvider, (request, token) => ValueTask.FromResult(new TreeGridCommitResult<Node>(
                TreeGridCommitStatus.Rejected, Issues: [new(request.Items.Single().Id, "Nome", "Invalid name")]))));
        grid.FindAll(".tree-edit")[1].Click();
        grid.Find(".tree-save").Click();
        await grid.InvokeAsync(() => grid.Instance.CollapseAsync(roots.First()));
        grid.Find(".tree-commit").Click();
        grid.WaitForAssertion(() => Assert.Equal(3, grid.Instance.VisibleRowCount));
        var cell = grid.Find("td[aria-invalid=true]");
        Assert.Contains("Invalid name", grid.Find("#" + cell.GetAttribute("aria-describedby")).TextContent);
        Assert.Equal(1, grid.Instance.PendingCount);
    }

    [Fact]
    public async Task RenameViewAsync_CopyDefaultAndReset_PreservesHiddenColumnsAndRejectsCollisions()
    {
        JSInterop.Setup<string?>("omniBlazor.storageGet", "omni.treeViews.columns").SetResult(null);
        JSInterop.Setup<bool>("omniBlazor.storageSet", _ => true).SetResult(true);
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.AllowSavedViews, true)
            .Add(g => g.AllowColumnSettings, true).Add(g => g.PreferenceKey, "columns"));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SetColumnVisible("Código", false)));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SetColumnVisible("Nome", false)));
        Assert.Single(grid.FindAll("th"));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SaveViewAsync("One")));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SetDefaultViewAsync("One")));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.RenameViewAsync("One", "Two", true)));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.RenameViewAsync("One", "TWO")));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.RenameViewAsync("One", "Three")));
        Assert.Single(grid.FindAll(".tree-view-default[aria-pressed=true]"));
        await grid.InvokeAsync(grid.Instance.ResetPresentation);
        Assert.Equal(2, grid.FindAll("th").Count);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyView("Three")));
        Assert.Single(grid.FindAll("th"));
        grid.Find(".tree-show").Click();
        Assert.Equal(2, grid.FindAll("th").Count);
        grid.Find(".tree-widen").Click();
        Assert.Single(grid.Instance.CaptureLayout().Widths);
        grid.Find(".tree-reset-width").Click();
        Assert.Empty(grid.Instance.CaptureLayout().Widths);
    }

    [Fact]
    public async Task ViewStore_AccountSwitchAndRejectedWrite_LoadsDefaultWithoutLeakingViews()
    {
        var store = new TreeGridTestViewStore();
        var grid = RenderGrid(CreateTree(), p => p.Add(g => g.AllowSavedViews, true)
            .Add(g => g.PreferenceKey, "First").Add(g => g.ViewStore, store));
        grid.WaitForAssertion(() => Assert.Equal("Código", grid.Find("th").TextContent.Trim()));
        store.Reject = true;
        Assert.False(await grid.InvokeAsync(() => grid.Instance.SaveViewAsync("Rejected")));
        Assert.Single(grid.FindAll(".tree-view-apply"));
        grid.Render(p => p.Add(g => g.PreferenceKey, "Second"));
        grid.WaitForAssertion(() => Assert.Equal("Second", grid.Find(".tree-views strong").TextContent));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.ApplyView("First")));
    }

    [Fact]
    public async Task SetColumnFilters_CalendarDate_IgnoresTimeOfDayInRange()
    {
        var day = new DateOnly(2026, 12, 20);
        var grid = Render<OmniTreeGrid<DateTime>>(p => p.Add(g => g.Items,
            new[] { day.ToDateTime(new(19, 0)), day.AddDays(1).ToDateTime(TimeOnly.MinValue) })
            .Add(g => g.Columns, builder =>
            {
                builder.OpenComponent<OmniTreeGridColumn<DateTime>>(0);
                builder.AddAttribute(1, "Title", "Day");
                builder.AddAttribute(2, "FilterType", ColumnFilterType.Date);
                builder.AddAttribute(3, "Property", (Func<DateTime, object>)(item => item));
                builder.CloseComponent();
            }));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.SetColumnFilters(
            new FilterDescriptor("Day", FilterOperator.Between, day, day))));
        Assert.Equal(1, grid.Instance.VisibleRowCount);
    }

    [Fact]
    public async Task SetTreeViewport_PreviousScrollAfterHome_KeepsKeyboardTarget()
    {
        var roots = Enumerable.Range(0, 500).Select(i => new Node(i.ToString(), $"Item {i}")).ToArray();
        var grid = RenderGrid(roots, p => p.Add(g => g.Virtualize, true).Add(g => g.ViewportRows, 10));
        grid.Find("tr[tabindex='0']").KeyDown("End");
        var scroller = grid.Find(".omni-tree-grid-scroller");
        var revision = int.Parse(scroller.GetAttribute("data-tree-window") ?? "0");
        grid.Find("tr[tabindex='0']").KeyDown("Home");
        await grid.InvokeAsync(() => grid.Instance.ApplyTreeScroll(490, revision));
        Assert.Equal("2", grid.Find("tr[tabindex='0']").GetAttribute("aria-rowindex"));
    }

    [Fact]
    public async Task ApplyTreeScroll_CurrentWindow_AllowsManualScrolling()
    {
        var roots = Enumerable.Range(0, 200).Select(i => new Node(i.ToString(), $"Item {i}")).ToArray();
        var grid = RenderGrid(roots, p => p.Add(g => g.Virtualize, true));
        var revision = int.Parse(grid.Find(".omni-tree-grid-scroller").GetAttribute("data-tree-window")!);
        await grid.InvokeAsync(() => grid.Instance.ApplyTreeScroll(100, revision));
        Assert.Single(grid.FindAll("[data-tree-index='100']"));
        Assert.Empty(grid.FindAll("[data-tree-index='0']"));
    }

    [Fact]
    public async Task CommitProvider_VirtualFieldFailure_IgnoresOldScrollAfterReturningToIssue()
    {
        var roots = Enumerable.Range(0, 100).Select(i => new Node(i.ToString(), $"Item {i}")).ToArray();
        var grid = RenderGrid(roots, p => p.Add(g => g.Virtualize, true)
            .Add(g => g.EditCopy, x => x with { })
            .Add(g => g.CommitProvider, (request, token) => ValueTask.FromResult(new TreeGridCommitResult<Node>(
                TreeGridCommitStatus.Rejected, Issues: [new(request.Items.Single().Id, "Nome", "Invalid name")]))));
        grid.Find(".tree-edit").Click();
        grid.Find(".tree-save").Click();
        await grid.InvokeAsync(() => grid.Instance.SetTreeViewport(70));
        var revision = int.Parse(grid.Find(".omni-tree-grid-scroller").GetAttribute("data-tree-window")!);
        grid.Find(".tree-commit").Click();
        grid.WaitForElement("td[aria-invalid=true]");
        await grid.InvokeAsync(() => grid.Instance.ApplyTreeScroll(70, revision));
        Assert.Single(grid.FindAll("td[aria-invalid=true]"));
    }
}
