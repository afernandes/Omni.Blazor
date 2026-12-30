using System.Diagnostics;
using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public class SelectionProviderVolumeTests : TestContextBase
{
    [Fact]
    public void Search_RepeatedRemoteQueriesSL18_RetainsOnlyTheLatestWindow()
    {
        var count = 0;
        var rows = Enumerable.Range(1, 1000).Select(n => $"Item {n}").ToArray();
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) =>
            {
                count++;
                return ValueTask.FromResult(new OmniItemsPage<string>(rows, 100000));
            })
            .Add(c => c.LoadMoreOnScroll, true)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.ProviderPageSize, 1000)
            .Add(c => c.MaxProviderItems, 1000));
        var input = cut.Find("input");
        input.Input("warm");
        var initial = cut.FindAll("[role=option]").Count;
        var start = GC.GetTotalAllocatedBytes(true);
        var timer = Stopwatch.StartNew();
        for (var n = 0; n < 30; n++)
            input.Input($"query {n}");
        timer.Stop();
        var bytes = GC.GetTotalAllocatedBytes(true) - start;
        var final = cut.FindAll("[role=option]").Count;
        Xunit.TestContext.Current.TestOutputHelper!.WriteLine(
            $"SL18 initial={initial} final={final} calls={count} bytes={bytes} elapsed={timer.Elapsed.TotalMilliseconds:F2}ms");
        Assert.Equal(31, count);
        Assert.InRange(initial, 1, 38);
        Assert.InRange(final, 1, 38);
        Assert.Empty(cut.FindAll(".omni-autocomplete-load-more"));
        input.KeyDown("Escape");
        Assert.Empty(cut.FindAll("[role=option]"));
    }

    [Fact]
    public async Task Search_OverlappingRemoteQueriesSL18_IgnoresAllLateResponses()
    {
        const int rounds = 100;
        var tokens = new List<CancellationToken>();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async ValueTask<OmniItemsPage<string>> Provider(OmniItemsRequest request, CancellationToken token)
        {
            tokens.Add(token);
            if (request.Search != "latest")
                await gate.Task;
            return new([request.Search!], 1);
        }

        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, Provider)
            .Add(c => c.LoadMoreOnScroll, true)
            .Add(c => c.DebounceMs, 0));
        var input = cut.Find("input");
        var pending = Enumerable.Range(0, rounds).Select(n => input.InputAsync($"old {n}")).ToArray();
        try
        {
            await input.InputAsync("latest");
            Assert.Equal(rounds + 1, tokens.Count);
            Assert.Equal(rounds, tokens.Count(t => t.IsCancellationRequested));
            Assert.Equal("latest", cut.Find("[role=option]").TextContent.Trim());
        }
        finally
        {
            gate.TrySetResult();
            await Task.WhenAll(pending).WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        }

        Assert.Equal("latest", Assert.Single(cut.FindAll("[role=option]")).TextContent.Trim());
    }

    [Fact]
    public void Search_RepeatedOpenCloseSL18_ReleasesEveryVisibleWindow()
    {
        const int cycles = 500;
        var calls = 0;
        var rows = Enumerable.Range(1, 1000).Select(n => $"Item {n}").ToArray();
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) =>
            {
                calls++;
                return ValueTask.FromResult(new OmniItemsPage<string>(rows, 100000));
            })
            .Add(c => c.LoadMoreOnScroll, true)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.ProviderPageSize, 1000)
            .Add(c => c.MaxProviderItems, 1000));
        var input = cut.Find("input");
        for (var cycle = 0; cycle < cycles; cycle++)
        {
            input.Input($"search {cycle}");
            Assert.InRange(cut.FindAll("[role=option]").Count, 1, 38);
            input.KeyDown("Escape");
            Assert.Empty(cut.FindAll("[role=option]"));
        }
        Assert.Equal(cycles, calls);
    }

    [Fact]
    public async Task Load_DistantWindowSL25_RetainsSearchAndReplacesRows()
    {
        using var coordinator = new ItemsProviderCoordinator<string>();
        var calls = new List<OmniItemsRequest>();
        var window = new RemoteOptionWindow<string>(["first"], 100000, "abc", 10, (request, _) =>
        {
            calls.Add(request);
            var rows = Enumerable.Range(request.Skip, request.Take).Select(n => n.ToString()).ToArray();
            return ValueTask.FromResult(new OmniItemsPage<string>(rows, 100000));
        }, coordinator, null, () => true, _ => { }, Task.FromException);
        var result = await window.LoadAsync(new(99983, 40, Xunit.TestContext.Current.CancellationToken));
        Assert.Equal([new("abc", 99983, 10), new("abc", 99993, 7)], calls);
        Assert.Equal(17, window.Count);
        Assert.Equal("99999", window[^1]);
        Assert.Equal(100000, result.TotalItemCount);
        Assert.False(window.ContainsIndex(0));
    }

    [Fact]
    public async Task Load_ReturnToRetainedRangeSL32_CancelsDistantRequest()
    {
        using var coordinator = new ItemsProviderCoordinator<string>();
        var pending = new TaskCompletionSource<OmniItemsPage<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var loading = new List<bool>();
        CancellationToken token = default;
        var window = new RemoteOptionWindow<string>(["first"], 100000, null, 10, (_, ct) =>
        {
            token = ct;
            return new(pending.Task);
        }, coordinator, null, () => true, loading.Add, Task.FromException);
        var ct = Xunit.TestContext.Current.CancellationToken;
        var distant = window.LoadAsync(new(90, 1, ct));
        var local = await window.LoadAsync(new(0, 1, ct));
        pending.SetResult(new(["late"], 100000));
        await distant;
        Assert.True(token.IsCancellationRequested);
        Assert.Equal([true, false], loading);
        Assert.Equal([0], local.Items);
        Assert.Equal("first", window[0]);
        Assert.Equal(0, window.Start);
    }

    [Fact]
    public async Task Load_ShrinkingRemoteTotalSL32_UsesReportedEnd()
    {
        using var coordinator = new ItemsProviderCoordinator<string>();
        var window = new RemoteOptionWindow<string>(["old"], 100000, null, 10,
            (_, _) => ValueTask.FromResult(new OmniItemsPage<string>([], 3)),
            coordinator, null, () => true, _ => { }, Task.FromException);
        var page = await window.LoadAsync(new(99990, 10, Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(3, page.TotalItemCount);
        Assert.Empty(page.Items);
        Assert.Empty(window);
    }

    [Theory]
    [InlineData(10000)]
    [InlineData(100000)]
    [InlineData(1000000)]
    public async Task Load_AlternatingBoundariesSL36_RetainsOneBoundedWindow(int total)
    {
        using var coordinator = new ItemsProviderCoordinator<int>();
        var calls = 0;
        var rows = 0;
        var window = new RemoteOptionWindow<int>([], total, null, 20, (request, token) =>
        {
            token.ThrowIfCancellationRequested();
            calls++;
            rows += request.Take;
            return ValueTask.FromResult(new OmniItemsPage<int>(
                Enumerable.Range(request.Skip, request.Take).ToArray(), total));
        }, coordinator, null, () => true, _ => { }, Task.FromException);
        var timer = Stopwatch.StartNew();
        for (var cycle = 0; cycle < 100; cycle++)
        {
            var start = cycle % 2 == 0 ? total - 38 : 0;
            var page = await window.LoadAsync(new(start, 80, Xunit.TestContext.Current.CancellationToken));
            Assert.Equal(total, page.TotalItemCount);
            Assert.Equal(38, window.Count);
            Assert.Equal(start, window[0]);
            Assert.Equal(start + 37, window[^1]);
        }
        timer.Stop();
        Assert.Equal(200, calls);
        Assert.Equal(3800, rows);
        Xunit.TestContext.Current.TestOutputHelper!.WriteLine(
            $"SL36 total={total} rows={rows} calls={calls} retained={window.Count} elapsed={timer.Elapsed.TotalMilliseconds:F2}ms");
    }

    [Fact]
    public void Search_DefaultMultiSelectSL42_KeepsOnlyTheExactLocalMatch()
    {
        var rows = Enumerable.Range(10000, 10000).Select(n => $"SKU {n}").ToArray();
        var cut = Render<OmniMultiSelect<string>>(p => p
            .Add(c => c.Items, rows)
            .Add(c => c.Searchable, true));
        cut.Find(".omni-multiselect-trigger").Click();
        var input = cut.Find("input");
        input.Input(rows[0]);
        Assert.Single(cut.FindAll("[role=option]"));
        var start = GC.GetTotalAllocatedBytes(true);
        var timer = Stopwatch.StartNew();
        for (var n = 1; n <= 20; n++)
            input.Input(rows[n]);
        timer.Stop();
        var bytes = GC.GetTotalAllocatedBytes(true) - start;
        Xunit.TestContext.Current.TestOutputHelper!.WriteLine(
            $"SL42 rows={rows.Length} queries=20 bytes={bytes} elapsed={timer.Elapsed.TotalMilliseconds:F2}ms");
        Assert.Equal(rows[20], Assert.Single(cut.FindAll("[role=option]")).TextContent.Trim());
        Assert.Empty(cut.FindAll("mark, textarea, .omni-choice-header, .omni-choice-shortcuts, .omni-choice-create"));
    }

    [Fact]
    public void Input_SynchronousProviderSL43_SkipsTransientBusyRender()
    {
        var calls = 0;
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.ItemsProvider, (request, _) =>
            {
                calls++;
                return ValueTask.FromResult(new OmniItemsPage<string>([request.Search!], 1));
            }));
        var input = cut.Find("input");
        input.Input("warm");
        var initial = cut.RenderCount;
        input.Input("final");
        var renders = cut.RenderCount - initial;
        Xunit.TestContext.Current.TestOutputHelper!.WriteLine($"SL43 renders={renders} calls={calls}");
        Assert.Equal(2, calls);
        Assert.Equal("final", cut.Find("[role=option]").TextContent.Trim());
        Assert.Equal("false", cut.Find("[role=listbox]").GetAttribute("aria-busy"));
        Assert.Equal(1, renders);
    }

    [Fact]
    public void KeyDown_RemoteWindowSL43_PreservesHeightAndSelectionWhileActiveRowMoves()
    {
        var rows = Enumerable.Range(0, 300).Select(n => $"Item {n}").ToArray();
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (_, _) => ValueTask.FromResult(new OmniItemsPage<string>(rows, rows.Length)))
            .Add(c => c.ProviderPageSize, rows.Length)
            .Add(c => c.DebounceMs, 0)
            .Add(c => c.Value, rows[0])
            .Add(c => c.LoadMoreOnScroll, true));
        var input = cut.Find("input");
        input.Input("Item");
        Assert.Single(cut.FindAll("[role=option].omni-selected.omni-active"));
        input.KeyDown("ArrowDown");
        Assert.Equal(rows[1], cut.Find("[role=option].omni-active").TextContent.Trim());
        Assert.Equal(rows[0], cut.Find("[role=option].omni-selected").TextContent.Trim());
        Assert.All(cut.FindAll("[role=option]"), row =>
        {
            Assert.Contains("omni-autocomplete-option", row.ClassList);
            Assert.Equal("height:36px", row.GetAttribute("style"));
        });
    }

    [Fact]
    public void TypeAhead_LargeLookupSL48_BindsBestKeyBeyondMountedWindow()
    {
        var rows = Enumerable.Range(0, 10000).Select(n => $"SKU {n:D5}").ToArray();
        var scores = 0;
        var cut = Render<OmniLookup<string, string>>(p => p
            .Add(c => c.Items, rows)
            .Add(c => c.ValueSelector, item => item[4..])
            .Add(c => c.TextSelector, item => item)
            .Add(c => c.SearchOptions, new OptionSearch<string>
            {
                Mode = OptionMatchMode.StartsWith,
                Relevance = (item, term) =>
                {
                    scores++;
                    return item == rows[^1] ? 1 : 0;
                }
            }));
        var trigger = cut.Find(".omni-select-trigger");
        trigger.Click();
        trigger.KeyDown("s");
        Assert.Equal(rows.Length, scores);
        Assert.InRange(cut.FindAll("[role=option]").Count, 1, 38);
        trigger.KeyDown("Enter");
        Assert.Equal("09999", cut.Instance.Value);
        Assert.Equal(rows[^1], cut.Find(".omni-select-value").TextContent.Trim());
    }

    [Fact]
    public void Search_WarmedRemoteWindowSL49_SeparatesProviderAndRenderCosts()
    {
        var rows = Enumerable.Range(0, 1000).Select(n => $"Row {n}").ToArray();
        var calls = 0;
        long providerTicks = 0;
        var cut = Render<OmniAutoComplete<string>>(p => p
            .Add(c => c.ItemsProvider, (request, _) =>
            {
                var start = Stopwatch.GetTimestamp();
                calls++;
                var page = new OmniItemsPage<string>(rows, 100000);
                providerTicks += Stopwatch.GetTimestamp() - start;
                return ValueTask.FromResult(page);
            })
            .Add(c => c.ProviderPageSize, 1000)
            .Add(c => c.MaxProviderItems, 1000)
            .Add(c => c.LoadMoreOnScroll, true)
            .Add(c => c.DebounceMs, 0));
        var input = cut.Find("input");
        for (var n = 0; n < 10; n++) input.Input($"warm {n}");
        for (var round = 0; round < 5; round++)
        {
            Measure("input", n => input.Input($"query {n}"));
            Measure("render", _ => cut.Render());
        }
        Assert.Equal(160, calls);
        Assert.InRange(cut.FindAll("[role=option]").Count, 1, 38);

        void Measure(string phase, Action<int> action)
        {
            providerTicks = 0;
            var renders = cut.RenderCount;
            var pause = GC.GetTotalPauseDuration();
            var bytes = GC.GetTotalAllocatedBytes(true);
            var start = Stopwatch.GetTimestamp();
            for (var n = 0; n < 30; n++) action(n);
            var elapsed = Stopwatch.GetElapsedTime(start);
            var allocated = GC.GetTotalAllocatedBytes(true) - bytes;
            var gc = GC.GetTotalPauseDuration() - pause;
            Assert.Equal(30, cut.RenderCount - renders);
            Xunit.TestContext.Current.TestOutputHelper!.WriteLine(
                $"SL49 {phase} us={elapsed.TotalMicroseconds:F0} provider={Stopwatch.GetElapsedTime(0, providerTicks).TotalMicroseconds:F0} gc={gc.TotalMicroseconds:F0} bytes={allocated}");
        }
    }

    [Theory]
    [InlineData("autocomplete")]
    [InlineData("select")]
    [InlineData("multi")]
    public void Close_RepeatedRemoteCyclesSL50_ReleasesUnselectedPageItems(string kind)
    {
        var pages = new List<WeakReference<string>>();
        ValueTask<OmniItemsPage<string>> Load(OmniItemsRequest request, CancellationToken token)
        {
            var rows = Enumerable.Range(0, 500).Select(n => $"Row {pages.Count}-{n}").ToArray();
            // The last item is never mounted, so we measure the page, not the renderer's DOM cache.
            pages.Add(new(rows[^1]));
            return ValueTask.FromResult(new OmniItemsPage<string>(rows, rows.Length));
        }

        Action<int> cycle;
        if (kind == "autocomplete")
        {
            var cut = Render<OmniAutoComplete<string>>(p => p
                .Add(c => c.ItemsProvider, Load)
                .Add(c => c.LoadMoreOnScroll, true)
                .Add(c => c.ProviderPageSize, 500)
                .Add(c => c.DebounceMs, 0));
            cycle = n =>
            {
                cut.Find("input").Input($"search {n}");
                cut.Find("input").KeyDown("Escape");
            };
        }
        else if (kind == "select")
        {
            var cut = Render<OmniSelect<string>>(p => p
                .Add(c => c.ItemsProvider, Load)
                .Add(c => c.LoadMoreOnScroll, true)
                .Add(c => c.ProviderPageSize, 500));
            cycle = _ =>
            {
                cut.Find(".omni-select-trigger").Click();
                cut.Find(".omni-select-trigger").KeyDown("Escape");
            };
        }
        else
        {
            var cut = Render<OmniMultiSelect<string>>(p => p
                .Add(c => c.ItemsProvider, Load)
                .Add(c => c.LoadMoreOnScroll, true)
                .Add(c => c.ProviderPageSize, 500));
            cycle = _ =>
            {
                cut.Find(".omni-multiselect-trigger").Click();
                cut.Find(".omni-multiselect-trigger").Click();
            };
        }
        for (var n = 0; n < 40; n++) cycle(n);
        Assert.Equal(40, pages.Count);
        GC.Collect();
        var retained = pages.Count(page => page.TryGetTarget(out _));
        GC.KeepAlive(cycle);
        Xunit.TestContext.Current.TestOutputHelper!.WriteLine($"SL50 {kind} cycles={pages.Count} retained={retained}");
        Assert.Equal(0, retained);
    }
}
