using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Tests.Performance;

public class InteractionCostTests(ITestOutputHelper output) : TestContextBase
{
    [Fact]
    public async Task Sort_LargePagedSource_OrdersOnlyRequestedWindow()
    {
        const int count = 100_000;
        int comparisons = 0;
        var rows = Enumerable.Range(0, count).Select(i => i * 7919 % count).ToArray();
        var keys = Enumerable.Range(0, count).Select(i => new ComparisonKey(i, Count)).ToArray();
        void Count() => comparisons++;
        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Data, rows)
            .Add(c => c.PageSize, 20)
            .Add(c => c.Columns, Columns<int>(i => keys[i])));
        int[] Page() => cut.FindAll("tbody tr").Select(tr => int.Parse(tr.TextContent.Trim())).ToArray();
        int js = JSInterop.Invocations.Count;
        await cut.Find("th.omni-grid-th-sort").ClickAsync(new());
        Assert.Equal(Enumerable.Range(0, 20), Page());
        int first = comparisons;
        comparisons = 0;
        await cut.Find(".omni-grid-pager button:last-child").ClickAsync(new());
        Assert.Equal(Enumerable.Range(20, 20), Page());
        int next = comparisons;
        comparisons = 0;
        await cut.Find("th.omni-grid-th-sort").ClickAsync(new());
        Assert.Equal(Enumerable.Range(count - 20, 20).Reverse(), Page());
        int descending = comparisons;
        output.WriteLine($"COST ascending={first} next={next} descending={descending} JS={JSInterop.Invocations.Count - js}");
        Assert.Equal(js, JSInterop.Invocations.Count);
        Assert.All(new[] { first, next, descending }, total => Assert.InRange(total, 1, 8 * count));
    }

    [Fact]
    public async Task Sort_DuplicateKeysAndFilteredLastPage_PreservesStableOrder()
    {
        string[] rows = ["B1", "A1", "B2", "A2", "A3", "B3"];
        var cut = Render<OmniDataGrid<string>>(p => p
            .Add(c => c.Data, rows)
            .Add(c => c.AllowSearch, true)
            .Add(c => c.PageSize, 2)
            .Add(c => c.Columns, Columns<string>(s => s[0])));
        string[] Page() => cut.FindAll("tbody tr").Select(tr => tr.TextContent.Trim()).ToArray();
        await cut.Find("th.omni-grid-th-sort").ClickAsync(new());
        Assert.Equal(["A1", "A2"], Page());
        await cut.Find(".omni-grid-pager button:last-child").ClickAsync(new());
        Assert.Equal(["A3", "B1"], Page());
        await cut.Find(".omni-grid-search input").InputAsync("B");
        Assert.Equal(["B1", "B2"], Page());
        await cut.Find(".omni-grid-pager button:last-child").ClickAsync(new());
        Assert.Equal(["B3"], Page());
    }

    [Fact]
    public async Task Search_OrderedLazySource_EnumeratesOnceAndOrdersOnlyFilteredWindow()
    {
        const int count = 100_000;
        int comparisons = 0;
        int passes = 0;
        var keys = Enumerable.Range(0, count).Select(i => new ComparisonKey(i, Count)).ToArray();
        void Count() => comparisons++;
        IEnumerable<int> Rows()
        {
            passes++;
            for (int i = 0; i < count; i++) yield return i * 7919 % count;
        }

        var cut = Render<OmniDataGrid<int>>(p => p
            .Add(c => c.Data, Rows())
            .Add(c => c.AllowSearch, true)
            .Add(c => c.PageSize, 20)
            .Add(c => c.Columns, Columns<int>(i => keys[i])));
        await cut.Find("th.omni-grid-th-sort").ClickAsync(new());
        passes = comparisons = 0;
        await cut.Find(".omni-grid-search input").InputAsync("1");
        var matches = Enumerable.Range(0, count).Where(i => i.ToString().Contains('1')).ToArray();
        output.WriteLine($"COST matches={matches.Length} comparisons={comparisons} passes={passes}");
        Assert.Equal(matches.Take(20), cut.FindAll("tbody tr").Select(row => int.Parse(row.TextContent.Trim())));
        Assert.Equal(1, passes);
        Assert.InRange(comparisons, 1, 8 * matches.Length);
    }

    private static RenderFragment Columns<T>(Func<T, object?> key) => builder =>
    {
        builder.OpenComponent<OmniDataGridColumn<T>>(0);
        builder.AddAttribute(1, "Title", "Key");
        builder.AddAttribute(2, "Property", key);
        builder.AddAttribute(3, "TextSelector", (Func<T, string?>)(item => item?.ToString()));
        builder.CloseComponent();
    };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NotifyValidationStateChanged_UnchangedValidity_SkipsUnrelatedTextBoxes(bool affix)
    {
        var model = new StrongBox<string>("value");
        var context = new EditContext(model);
        var field = context.Field(nameof(model.Value));
        var store = new ValidationMessageStore(context);
        var cut = Render<OmniTextBox>(p => p
            .AddCascadingValue(context)
            .Add(c => c.ValueExpression, () => model.Value)
            .Add(c => c.LeadingIcon, affix ? "search" : null));
        var before = cut.RenderCount;
        for (int i = 0; i < 100; i++) await cut.InvokeAsync(context.NotifyValidationStateChanged);
        int redundant = cut.RenderCount - before;
        store.Add(field, "First");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.Contains("omni-invalid", cut.Find("input").ClassList);
        before = cut.RenderCount;
        store.Add(field, "Second");
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        int second = cut.RenderCount - before;
        store.Clear(field);
        await cut.InvokeAsync(context.NotifyValidationStateChanged);
        Assert.DoesNotContain("omni-invalid", cut.Find("input").ClassList);
        output.WriteLine($"COST affix={affix} unchanged={redundant} secondError={second}");
        Assert.Equal(0, redundant);
        Assert.Equal(0, second);
    }
}
