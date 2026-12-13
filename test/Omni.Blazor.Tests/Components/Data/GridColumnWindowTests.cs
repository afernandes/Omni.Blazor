using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class GridColumnWindowTests : TestContextBase
{
    private static RenderFragment Columns(string width = "100px") => builder =>
    {
        for (int i = 0; i < 100; i++)
        {
            int column = i;
            builder.OpenComponent<OmniDataGridColumn<int>>(0);
            builder.SetKey(i);
            builder.AddAttribute(1, "Title", $"C{i}");
            builder.AddAttribute(2, "Width", width);
            builder.AddAttribute(3, "Property", (Func<int, object?>)(row => row * 100 + column));
            if (i == 0 || i == 99)
                builder.AddAttribute(4, "Frozen", i == 0 ? FrozenPosition.Left : FrozenPosition.Right);
            builder.CloseComponent();
        }
    };

    [Fact]
    public async Task Scroll_MiddleWindow_KeepsFrozenColumnsAndOriginalResizeIndices()
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1, 2 }).Add(g => g.VirtualizeColumns, true)
            .Add(g => g.ColumnOverscan, 0).Add(g => g.AllowColumnResize, true));
        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(1, 4200, 300));
        Assert.Equal("100", cut.Find("table").GetAttribute("aria-colcount"));
        Assert.Equal(["1", "43", "44", "45", "100"], cut.FindAll("thead th[aria-colindex]")
            .Select(c => c.GetAttribute("aria-colindex")!).ToArray());
        Assert.Equal("142", cut.Find("tbody td[aria-colindex='43']").TextContent.Trim());
        Assert.Equal(2, cut.FindAll("thead .omni-grid-gap").Count);
        await cut.InvokeAsync(() => cut.Instance.OnColumnResized(42, 170));
        Assert.Contains("170px", cut.Find("col[id$='-42']").GetAttribute("style"));
        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(0, 0, 600));
        Assert.Empty(cut.FindAll("col[id$='-2']"));
    }

    [Fact]
    public async Task Scroll_WithinOverscan_DoesNotRenderUntilBoundaryChanges()
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1 }).Add(g => g.VirtualizeColumns, true)
            .Add(g => g.ColumnOverscan, 0));
        var before = cut.RenderCount;
        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(1, 10, 1024));
        Assert.Equal(before, cut.RenderCount);
        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(1, 76, 1024));
        Assert.Empty(cut.FindAll("th[aria-colindex='12']"));
        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(1, 77, 1024));
        Assert.Single(cut.FindAll("th[aria-colindex='12']"));
    }

    [Fact]
    public async Task PasteRange_ReplacedPage_DiscardsPendingSelectionAndLateEvents()
    {
        var applied = 0;
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1, 2 }).Add(g => g.AllowCellRange, true)
            .Add(g => g.ValidatePaste, _ => null).Add(g => g.CellsPasted, _ => applied++));
        var version = int.Parse(cut.Find(".omni-grid-scroller").GetAttribute("data-range-version")!);
        await cut.InvokeAsync(() => cut.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        cut.Render(p => p.Add(g => g.Data, new[] { 2, 1 }));
        await cut.InvokeAsync(() => cut.Instance.GridSelectCells(version, 0, 1, 0, 1));
        await cut.InvokeAsync(() => cut.Instance.GridPasteCells(version, "12"));
        Assert.Empty(cut.Instance.CopyRange());
        Assert.Equal(0, applied);
    }

    [Theory]
    [InlineData(false, "100px")]
    [InlineData(true, "12%")]
    public void Render_DisabledOrRelativeWidth_PreservesAllColumns(bool enabled, string width)
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns(width))
            .Add(g => g.Data, new[] { 1 }).Add(g => g.VirtualizeColumns, enabled));
        Assert.Equal(100, cut.FindAll("tbody td").Count);
    }

    [Fact]
    public async Task SelectRange_BackwardsAcrossWindow_CopiesLogicalRows()
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1, 2 }).Add(g => g.VirtualizeColumns, true).Add(g => g.AllowCellRange, true));
        await cut.InvokeAsync(() => cut.Instance.SelectRangeAsync(new(1, 52, 0, 51)));
        Assert.Equal("151\t152\n251\t252", cut.Instance.CopyRange());
        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(1, 5000, 500));
        Assert.Equal(4, cut.FindAll("td[aria-selected=true]").Count);
        await cut.InvokeAsync(() => cut.Instance.SelectRangeAsync(null));
        Assert.Empty(cut.Instance.CopyRange());
    }

    [Fact]
    public async Task PasteRange_InvalidOrOutOfBounds_AppliesOnlyCompleteValidBatch()
    {
        var batches = new List<IReadOnlyList<DataGridCellChange<int>>>();
        var failures = new List<string>();
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1, 2 }).Add(g => g.AllowCellRange, true)
            .Add(g => g.ValidatePaste, cells => cells.Any(c => c.Text == "!") ? "invalid" : null)
            .Add(g => g.CellsPasted, batches.Add).Add(g => g.PasteRejected, failures.Add));
        await cut.InvokeAsync(() => cut.Instance.SelectRangeAsync(new(0, 98, 0, 98)));
        foreach (var text in new[] { "1\t2\n3", "1\t2\t3", "1\t2\n3\t!", new string('x', 1_048_577), "1\t2\r\n3\t4\r\n" })
            await cut.InvokeAsync(() => cut.Instance.PasteRangeAsync(text));
        Assert.Equal(["shape", "bounds", "invalid", "size"], failures);
        var batch = Assert.Single(batches);
        Assert.Equal(["1", "2", "3", "4"], batch.Select(x => x.Text));
        Assert.Equal("C99", batch[3].PropertyName);
        Assert.Equal(2, batch[3].Item);
    }
}
