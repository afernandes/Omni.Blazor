using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Omni.Blazor.Tests.Performance;

public class ComponentWorkTests(ITestOutputHelper output) : TestContextBase
{
    private const int RowCount = 100_000;

    // Synchronous Release path. Include bUnit rendering, but exclude test setup,
    // data creation, warm-up and DOM assertions. Budgets allow runner variation.
    [Theory]
    [InlineData(false, false, 200_000)]
    [InlineData(true, false, 200_000)]
    [InlineData(false, true, 200_000)]
    public async Task RefreshAsync_LargeLocalPage_ConstrainsAllocations(bool search, bool aggregates, long budget)
    {
        var rows = Enumerable.Range(0, RowCount).Select(i => $"Row {i}").ToArray();
        int rowCalls = 0;
        var cut = Render<OmniDataGrid<string>>(p => p
            .Add(c => c.Data, rows)
            .Add(c => c.PageSize, 10)
            .Add(c => c.AllowSearch, true)
            .Add(c => c.RowClass, _ => { rowCalls++; return null; })
            .Add(c => c.ShowAggregateRow, aggregates)
            .Add(c => c.Columns, Column(AggregateFunction.Sum)));
        if (search) await cut.Find(".omni-grid-search input").InputAsync("  rOw 99999  ");

        const int repetitions = 10;
        var column = cut.FindComponent<OmniDataGridColumn<string>>();
        int columnRenders = 0;
        long allocated = 0;
        int renders = 0;
        int calls = 0;
        await cut.InvokeAsync(async () =>
        {
            for (int i = 0; i < 3; i++) await cut.Instance.RefreshAsync();
            int thread = Environment.CurrentManagedThreadId;
            rowCalls = 0;
            int columnStart = column.RenderCount;
            int initialRenders = cut.RenderCount;
            int initialCalls = JSInterop.Invocations.Count;
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < repetitions; i++)
            {
                await cut.Instance.RefreshAsync();
                if (thread != Environment.CurrentManagedThreadId)
                    throw new InvalidOperationException("Allocation measurement crossed renderer threads.");
            }
            allocated = (GC.GetAllocatedBytesForCurrentThread() - start) / repetitions;
            renders = cut.RenderCount - initialRenders;
            columnRenders = column.RenderCount - columnStart;
            calls = JSInterop.Invocations.Count - initialCalls;
        });

        output.WriteLine($"MEASURE grid search={search} aggregates={aggregates} bytes={allocated} batches={renders} column={columnRenders} rowCalls={rowCalls} js={calls}");
        Assert.Equal(search ? 1 : 10, cut.FindAll("tbody tr").Count);
        if (search) Assert.Contains("Row 99999", cut.Find("tbody").TextContent);
        if (aggregates) Assert.Contains("100000", cut.Find("tfoot").TextContent);
        Assert.Equal(0, columnRenders);
        Assert.Equal((search ? 1 : 10) * repetitions, rowCalls);
        Assert.Equal(0, calls);
        Assert.InRange(allocated, 1, budget);
    }

    private static RenderFragment Column(AggregateFunction aggregate) => builder =>
    {
        builder.OpenComponent<OmniDataGridColumn<string>>(0);
        builder.AddAttribute(1, "Title", "Rows");
        builder.AddAttribute(2, "Property", (Func<string, object?>)(row => row));
        builder.AddAttribute(3, "Aggregate", aggregate);
        builder.AddAttribute(4, "AggregateProperty", (Func<string, decimal>)(_ => 1m));
        builder.AddAttribute(5, "AggregateFormat", (Func<object?, string>)(value => $"{value}"));
        builder.CloseComponent();
    };

    [Fact]
    public async Task DisposeAsync_RepeatedViewportSubscriptions_ReleasesEveryListener()
    {
        const string subscribe = "omniBlazor.subscribeViewport";
        const string unsubscribe = "omniBlazor.unsubscribeViewport";
        JSInterop.Setup<string>(subscribe, _ => true).SetResult("md");
        var service = Services.GetRequiredService<BreakpointService>();
        for (int i = 0; i < 100; i++)
        {
            var cut = Render<OmniHidden>();
            Assert.Equal(1, service.SubscriberCount);
            await cut.Instance.DisposeAsync();
            Assert.Equal(0, service.SubscriberCount);
        }
        var registered = JSInterop.Invocations[subscribe];
        var released = JSInterop.Invocations[unsubscribe];
        output.WriteLine($"MEASURE viewport registered={registered.Count} released={released.Count} pending={service.SubscriberCount}");
        Assert.Equal(100, registered.Count);
        Assert.Equal(registered.Select(x => x.Arguments[0]), released.Select(x => x.Arguments[0]));
    }

    [Fact]
    public void Render_SelectedValueAtEnd_ResolvesTextOnce()
    {
        var items = Enumerable.Range(1, RowCount).ToArray();
        var probes = 0;
        var labels = 0;
        var cut = Render<OmniSelect<int>>(p => p
            .Add(c => c.Items, items)
            .Add(c => c.Value, RowCount)
            .Add(c => c.ValueSelector, i => { probes++; return i; })
            .Add(c => c.TextSelector, i => { labels++; return $"Item {i}"; }));
        output.WriteLine($"MEASURE select probes={probes} labels={labels} renders={cut.RenderCount}");
        Assert.Equal("Item 100000", cut.Find(".omni-select-value").TextContent);
        Assert.Equal("Item 100000", cut.Find("button").GetAttribute("aria-label"));
        Assert.Equal(RowCount, probes);
        Assert.Equal(1, labels);
    }

    [Fact]
    public async Task NotifyValidationStateChanged_UnrelatedChanges_SkipsUnchangedMessages()
    {
        var model = new StrongBox<string>("value");
        var context = new EditContext(model);
        var store = new ValidationMessageStore(context);
        var field = context.Field(nameof(model.Value));
        var other = context.Field("Other");
        var cut = Render<OmniValidationMessage<string>>(p => p
            .AddCascadingValue(context)
            .Add(c => c.For, () => model.Value));
        store.Add(field, "Required");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal("Required", cut.Find(".omni-validation-message-item").TextContent);
        var before = cut.RenderCount;
        for (int i = 0; i < 100; i++)
        {
            store.Clear(other);
            store.Add(other, $"Other {i}");
            await cut.InvokeAsync(context.NotifyValidationStateChanged);
        }
        var renders = cut.RenderCount - before;
        output.WriteLine($"MEASURE validation unchanged={renders}");
        store.Clear(field);
        store.Add(field, "Invalid");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal("Invalid", cut.Find(".omni-validation-message-item").TextContent);
        store.Clear(field);
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Empty(cut.FindAll(".omni-validation-message-item"));
        Assert.Equal(0, renders);
    }

    [Fact]
    public async Task RefreshAsync_MultipleAggregates_SharesOnlyCurrentFooterSnapshot()
    {
        var enumerations = 0;
        var rows = new[] { "10", "20", "invalid" };
        IEnumerable<string> Source()
        {
            enumerations++;
            foreach (var row in rows) yield return row;
        }

        RenderFragment columns = builder =>
        {
            foreach (var function in Enum.GetValues<AggregateFunction>())
            {
                builder.OpenComponent<OmniDataGridColumn<string>>(0);
                builder.SetKey(function);
                builder.AddAttribute(1, "Title", function.ToString());
                builder.AddAttribute(2, "Property", (Func<string, object?>)(row => row));
                builder.AddAttribute(3, "Aggregate", function);
                builder.AddAttribute(4, "AggregateFormat", (Func<object?, string>)(value => $"{value}"));
                builder.CloseComponent();
            }
        };

        var cut = Render<OmniDataGrid<string>>(p => p
            .Add(c => c.Data, Source())
            .Add(c => c.PageSize, 1)
            .Add(c => c.AllowSearch, true)
            .Add(c => c.ShowAggregateRow, true)
            .Add(c => c.Columns, columns));
        string[] Values() => cut.FindAll(".omni-grid-aggregate-value").Select(x => x.TextContent).ToArray();

        enumerations = 0;
        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        var passes = enumerations;
        output.WriteLine($"MEASURE grid aggregate source passes={passes}");
        Assert.Equal(["30", "15", "3", "10", "20"], Values());
        rows[1] = "40";
        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        Assert.Equal(["50", "25", "3", "10", "40"], Values());
        await cut.Find(".omni-grid-search input").InputAsync("40");
        Assert.Equal(["40", "40", "1", "40", "40"], Values());
        await cut.Find(".omni-grid-search input").InputAsync("invalid");
        Assert.Equal(["—", "—", "1", "—", "—"], Values());
        Assert.Equal(2, passes);
    }

    [Fact]
    public async Task RefreshAsync_LastPageShrinks_ClampsPageAndPreservesSourceOrder()
    {
        var rows = new List<string> { "A", "B", "C" };
        var cut = Render<OmniDataGrid<string>>(p => p
            .Add(c => c.Data, rows)
            .Add(c => c.PageSize, 2)
            .Add(c => c.Columns, Column(AggregateFunction.Count)));
        await cut.Find(".omni-grid-pager button:last-child").ClickAsync(new());
        Assert.Equal("C", cut.Find("tbody td").TextContent.Trim());
        rows.RemoveAt(2);
        rows[1] = "D";
        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());
        Assert.Equal(["A", "D"], cut.FindAll("tbody tr").Select(x => x.TextContent.Trim()));
        Assert.Empty(cut.FindAll(".omni-grid-pager"));
    }

    [Fact]
    public async Task NotifyValidationStateChanged_OnlyHiddenMessagesChange_SkipsRenderUntilFirstChanges()
    {
        var model = new StrongBox<string>("value");
        var context = new EditContext(model);
        var store = new ValidationMessageStore(context);
        var field = context.Field(nameof(model.Value));
        store.Add(field, "First");
        var cut = Render<OmniValidationMessage<string>>(p => p
            .AddCascadingValue(context)
            .Add(c => c.ShowAll, false)
            .Add(c => c.For, () => model.Value));
        var before = cut.RenderCount;
        store.Add(field, "Second");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal(before, cut.RenderCount);
        store.Clear(field);
        store.Add(field, "Second");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Equal("Second", cut.Find(".omni-validation-message-item").TextContent);
    }

    [Fact]
    public async Task Render_SameSizeLocalOptions_RefreshesSnapshotWithinBudget()
    {
        var items = Enumerable.Range(1, RowCount).ToArray();
        var cut = Render<OmniSelect<int>>(p => p
            .Add(c => c.Items, items)
            .Add(c => c.Value, 0)
            .Add(c => c.ValueSelector, item => item % RowCount));
        Assert.Equal("100000", cut.Find(".omni-select-value").TextContent);

        const int repetitions = 10;
        long allocated = 0;
        await cut.InvokeAsync(() =>
        {
            for (int i = 0; i < 3; i++) cut.Render(p => p.Add(c => c.Items, items));
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < repetitions; i++)
            {
                items[^1] = (i + 2) * RowCount;
                cut.Render(p => p.Add(c => c.Items, items));
            }
            allocated = (GC.GetAllocatedBytesForCurrentThread() - start) / repetitions;
        });

        output.WriteLine($"MEASURE select refresh bytes={allocated}");
        Assert.Equal("1100000", cut.Find(".omni-select-value").TextContent);
        cut.Render(p => p.Add(c => c.Items, new[] { 200000, 1 }));
        Assert.Equal("200000", cut.Find(".omni-select-value").TextContent);
        Assert.InRange(allocated, 1, 200_000);
    }
}
