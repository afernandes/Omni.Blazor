using Bunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class GridColumnWindowTests : TestContextBase
{
    [Fact]
    public async Task DataProvider_Sqlite_OrdersAndPagesBeforeMaterialization()
    {
        await using var db = new GridStockContext("Data Source=:memory:");
        await db.Database.OpenConnectionAsync(Xunit.TestContext.Current.CancellationToken);
        await db.Database.EnsureCreatedAsync(Xunit.TestContext.Current.CancellationToken);
        db.Stock.AddRange(Enumerable.Range(1, 101).Select(id => new GridStock { Id = id }));
        await db.SaveChangesAsync(Xunit.TestContext.Current.CancellationToken);
        db.ChangeTracker.Clear();
        var pages = new List<int[]>();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns(count: 3))
            .Add(g => g.AllowPaging, true).Add(g => g.PageSize, 10)
            .Add(g => g.DataProvider, async (query, token) =>
            {
                var rows = db.Stock.Where(s => s.Id % 2 == 1);
                var ids = await rows.OrderByDescending(s => s.Id).Skip(query.Skip).Take(query.Top)
                    .Select(s => s.Id).ToArrayAsync(token);
                pages.Add(ids);
                return new GridLoadResult<int>(ids, await rows.CountAsync(token));
            }));
        Assert.Equal(101, pages[0][0]);
        await grid.FindAll(".omni-grid-pager button").Last().ClickAsync();
        Assert.Equal(Enumerable.Range(0, 10).Select(i => 81 - i * 2), pages[^1]);
        Assert.Empty(db.ChangeTracker.Entries());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CommitBatchAsync_SqliteConcurrentWriter_RollsBackOrReconcilesLostReply(bool conflict)
    {
        string connection = $"Data Source={Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False";
        await using var first = new GridStockContext(connection);
        await first.Database.OpenConnectionAsync(Xunit.TestContext.Current.CancellationToken);
        await first.Database.EnsureCreatedAsync(Xunit.TestContext.Current.CancellationToken);
        first.Stock.AddRange(new GridStock { Id = 1 }, new GridStock { Id = 2 });
        await first.SaveChangesAsync(Xunit.TestContext.Current.CancellationToken);
        await using var second = new GridStockContext(connection);
        int writes = 0;
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.Columns, Columns(count: 3)).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.BatchVersionSelector, id => first.Stock.Local.Single(s => s.Id == id).Version)
            .Add(g => g.CommitProvider, async (request, token) =>
            {
                writes++;
                foreach (var cell in request.Cells)
                {
                    var row = first.Stock.Local.Single(s => s.Id == cell.Item);
                    row.Quantity = int.Parse(cell.Text, System.Globalization.CultureInfo.InvariantCulture);
                    row.Version = (int)request.Versions[cell.Row] + 1;
                    row.Operation = request.OperationId;
                }
                try
                {
                    await first.SaveChangesAsync(token);
                }
                catch (DbUpdateConcurrencyException)
                {
                    var current = await second.Stock.AsNoTracking().SingleAsync(s => s.Id == 2, token);
                    return new GridBatchResult(GridBatchStatus.Conflict, Issues:
                        [new(1, 1, "Conflict", current.Quantity.ToString(), current.Version)]);
                }
                throw new IOException("Connection lost after commit");
            }));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42\n43"));
        Assert.Equal(2, grid.Instance.PendingChanges);
        if (conflict)
            await second.Stock.Where(s => s.Id == 2).ExecuteUpdateAsync(setters =>
                setters.SetProperty(s => s.Quantity, 7).SetProperty(s => s.Version, 1),
                Xunit.TestContext.Current.CancellationToken);
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal(1, writes);
        var stored = await second.Stock.AsNoTracking().OrderBy(s => s.Id).ToListAsync(Xunit.TestContext.Current.CancellationToken);
        if (conflict)
        {
            Assert.Equal(new[] { 0, 7 }, stored.Select(s => s.Quantity));
            Assert.Null(grid.Instance.UnconfirmedOperation);
            Assert.True(await grid.InvokeAsync(() => grid.Instance.ResolveCellConflict(1, 1, true)));
            Assert.Equal(2, grid.Instance.PendingChanges);
        }
        else
        {
            Assert.Equal(new[] { 42, 43 }, stored.Select(s => s.Quantity));
            var id = Assert.IsType<Guid>(grid.Instance.UnconfirmedOperation);
            Assert.All(stored, row => Assert.Equal(id, row.Operation));
            Assert.True(await grid.InvokeAsync(() => grid.Instance.ReconcileBatch(id, true)));
            Assert.Equal(0, grid.Instance.PendingChanges);
        }
    }

    [Fact]
    public async Task GridFill_AposDescarte_NaoEmiteRejeicao()
    {
        var failures = new List<string>();
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, Enumerable.Range(1, 101).ToArray()).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowPaging, false).Add(g => g.VirtualizeColumns, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.AllowFillHandle, true)
            .Add(g => g.ValidatePaste, _ => null).Add(g => g.CellsPasted, _ => { })
            .Add(g => g.PasteRejected, failures.Add));
        var version = int.Parse(cut.Find(".omni-grid-scroller").GetAttribute("data-range-version")!);
        await cut.InvokeAsync(() => cut.Instance.SelectRangeAsync(new(0, 0, 0, 0)));
        await cut.InvokeAsync(cut.Instance.Dispose);

        await cut.InvokeAsync(() => cut.Instance.GridFill(version, 100, 99));

        Assert.Empty(failures);
    }

    [Fact]
    public async Task CommitBatchAsync_ConcurrentCommitAndFailure_PreservesDraftForRetry()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true)
            .Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.CellsPasted, async batch =>
            {
                Assert.Equal("42", Assert.Single(batch).Text);
                if (++calls == 1)
                {
                    started.SetResult();
                    await release.Task;
                    throw new IOException("Save failed");
                }
            }));
        await cut.InvokeAsync(() => cut.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await cut.InvokeAsync(() => cut.Instance.PasteRangeAsync("42"));
        var first = cut.InvokeAsync(cut.Instance.CommitBatchAsync);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(cut.Instance.CommitBatchAsync);
        await cut.InvokeAsync(cut.Instance.CancelBatch);
        release.SetResult();
        await Assert.ThrowsAsync<IOException>(() => first);
        Assert.Equal(1, calls);
        Assert.Equal(1, cut.Instance.PendingChanges);

        await cut.InvokeAsync(cut.Instance.CommitBatchAsync);
        Assert.Equal(2, calls);
        Assert.Equal(0, cut.Instance.PendingChanges);
    }

    [Fact]
    public async Task GridBeginEdit_RejectedText_KeepsDraftUntilRetryOrEscape()
    {
        var batches = new List<IReadOnlyList<DataGridCellChange<int>>>();
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1, 2 }).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowCellEditing, true)
            .Add(g => g.ValidatePaste, cells => cells[0].Text == "!" ? "invalid" : null)
            .Add(g => g.CellsPasted, batches.Add));
        var version = int.Parse(cut.Find(".omni-grid-scroller").GetAttribute("data-range-version")!);
        await cut.InvokeAsync(() => cut.Instance.GridBeginEdit(version, 0, 1));
        const string editor = ".omni-grid-cell-editor";
        cut.Find(editor).Input("!");
        cut.Find(editor).KeyDown("Enter");
        Assert.Equal("!", cut.Find(editor).GetAttribute("value"));
        Assert.Equal("true", cut.Find(editor).GetAttribute("aria-invalid"));
        await cut.InvokeAsync(() => cut.Instance.GridBeginEdit(version, 1, 1));
        Assert.Equal("!", cut.Find(editor).GetAttribute("value"));
        cut.Find(editor).Input("42");
        cut.Find(editor).KeyDown("Enter");
        Assert.Equal("42", Assert.Single(Assert.Single(batches)).Text);
        Assert.Empty(cut.FindAll(editor));

        await cut.InvokeAsync(() => cut.Instance.GridBeginEdit(version, 0, 1));
        cut.Find(editor).Input("!");
        cut.Find(editor).KeyDown("Enter");
        cut.Find(editor).KeyDown("Escape");
        Assert.Empty(cut.FindAll(editor));
        Assert.Empty(cut.FindAll("td[aria-invalid=true]"));
        Assert.Single(batches);
    }

    [Fact]
    public async Task GridViewportMeasured_RemWidth_ReactsToRootFontAndRejectsStaleObserver()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns("6.25rem"))
            .Add(g => g.Data, new[] { 1 }).Add(g => g.VirtualizeColumns, true));
        await grid.Instance.GridViewportMeasured(1, 0, 600, 20);
        await grid.Instance.GridViewportMeasured(0, 0, 600, 12);
        Assert.Contains("width:125px", grid.Find("col[id]").GetAttribute("style"));
        Assert.InRange(grid.FindAll("tbody td").Count, 2, 14);
    }

    [Fact]
    public async Task GridViewportMeasured_ExternalEditors_OnlyPinsLastFocusedColumn()
    {
        RenderFragment columns = builder =>
        {
            for (var index = 0; index < 100; index++)
            {
                builder.OpenComponent<OmniDataGridColumn<int>>(0);
                builder.SetKey(index);
                builder.AddAttribute(1, "Title", $"C{index}");
                builder.AddAttribute(2, "Width", "100px");
                builder.AddAttribute(3, "VirtualizeEditor", true);
                builder.AddAttribute(4, "EditTemplate", (RenderFragment<int>)(_ => b => b.AddContent(0, "Draft")));
                builder.CloseComponent();
            }
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, columns)
            .Add(g => g.Data, new[] { 1 }).Add(g => g.VirtualizeColumns, true)
            .Add(g => g.EditMode, DataGridEditMode.Row));
        grid.Find("tbody .omni-grid-edit-actions button").Click();
        grid.Find("td[aria-colindex='2']").FocusIn();
        await grid.Instance.GridViewportMeasured(1, 4000, 500, 16);
        Assert.Equal("Draft", grid.Find("td[aria-colindex='2']").TextContent.Trim());
        Assert.Empty(grid.FindAll("td[aria-colindex='1']"));
        Assert.InRange(grid.FindAll("td[aria-colindex]").Count, 5, 14);
    }

    [Fact]
    public async Task GridViewportChanged_PercentDuringEdit_RecalculatesWithoutMountingWholeRow()
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns("12%"))
            .Add(g => g.Data, new[] { 1 }).Add(g => g.VirtualizeColumns, true)
            .Add(g => g.EditMode, DataGridEditMode.Row));
        cut.Find("tbody .omni-grid-edit-actions button").Click();
        Assert.InRange(cut.FindAll("tbody td").Count, 2, 25);
        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(1, 4200, 500));
        Assert.Contains("width:60px", cut.Find("col[id]").GetAttribute("style"));
        Assert.InRange(cut.FindAll("tbody td").Count, 2, 25);
        Assert.Equal(2, cut.FindAll("tbody .omni-grid-edit-actions button").Count);
    }

    [Fact]
    public void BeginEdit_ValueTypeRows_OnlyEditsSelectedRowAndAllowsCancel()
    {
        var saved = new List<int>();
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 0, 0, 1 })
            .Add(g => g.EditMode, DataGridEditMode.Row)
            .Add(g => g.RowUpdated, saved.Add));
        const string actions = "tbody .omni-grid-edit-actions button[aria-label]";
        cut.FindAll(actions)[1].Click();
        Assert.Equal(4, cut.FindAll(actions).Count);
        cut.FindAll(actions)[2].Click();
        Assert.Empty(saved);
        cut.FindAll(actions)[2].Click();
        cut.FindAll(actions)[2].Click();
        Assert.Equal([1], saved);
        Assert.Equal(3, cut.FindAll(actions).Count);
    }

    [Fact]
    public async Task DisposeAsync_ViewportImportPending_CancelsObservationAndDetachesOnce()
    {
        var pending = JSInterop.SetupVoid("omniBlazor.gridObserveViewport", _ => true);
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1 }).Add(g => g.VirtualizeColumns, true));
        var invocation = Assert.Single(pending.Invocations);
        Assert.False(invocation.CancellationToken?.IsCancellationRequested);

        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
        Assert.True(invocation.CancellationToken?.IsCancellationRequested);
        pending.SetVoidResult();
        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
        JSInterop.VerifyInvoke("omniBlazor.gridDetachViewport", 1);
    }

    [Fact]
    public async Task GridViewportChanged_AfterDisposal_IgnoresLateCallback()
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1 }).Add(g => g.VirtualizeColumns, true));
        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
        var renders = cut.RenderCount;
        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(1, 5000, 400));
        Assert.Equal(renders, cut.RenderCount);
        JSInterop.VerifyInvoke("omniBlazor.gridObserveViewport", 1);
        JSInterop.VerifyInvoke("omniBlazor.gridDetachViewport", 1);
    }

    internal static RenderFragment Columns(string width = "100px", int count = 100) => builder =>
    {
        for (int i = 0; i < count; i++)
        {
            int column = i;
            builder.OpenComponent<OmniDataGridColumn<int>>(0);
            builder.SetKey(i);
            builder.AddAttribute(1, "Title", $"C{i}");
            builder.AddAttribute(2, "Width", width);
            builder.AddAttribute(3, "Property", (Func<int, object?>)(row => row * 100 + column));
            if (i == 0 || i == count - 1)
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

    [Theory]
    [InlineData(" 100PX ")]
    [InlineData("100px")]
    public async Task Scroll_PixelWidths_OnlyMountsWindowAndFrozenEdges(string width)
    {
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns(width))
            .Add(g => g.Data, new[] { 1 }).Add(g => g.VirtualizeColumns, true)
            .Add(g => g.ColumnOverscan, 0));

        await cut.InvokeAsync(() => cut.Instance.GridViewportChanged(1, 4200, 300));

        var cells = cut.FindAll("tbody td[aria-colindex]");
        Assert.Equal(["1", "43", "44", "45", "100"], cells.Select(c => c.GetAttribute("aria-colindex")!).ToArray());
        Assert.Contains("left: 0px", cells[0].GetAttribute("style"));
        Assert.Contains("right: 0px", cells[^1].GetAttribute("style"));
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

    [Fact]
    public async Task Batch_FillUndoRedoAndCommit_PublishesOneValidatedRectangle()
    {
        var batches = new List<IReadOnlyList<DataGridCellChange<int>>>();
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1, 2 }).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.AllowFillHandle, true)
            .Add(g => g.AllowMultipleRanges, true).Add(g => g.FrozenRows, 1)
            .Add(g => g.ColumnGroup, _ => "Group").Add(g => g.CellClass, (_, c) => c == 1 ? "flag" : null)
            .Add(g => g.ValidatePaste, edits => edits.Any(e => e.Text == "!") ? "invalid" : null)
            .Add(g => g.CellsPasted, batches.Add));
        var version = int.Parse(cut.Find(".omni-grid-scroller").GetAttribute("data-range-version")!);
        Assert.Equal("100", cut.Find("th[scope=colgroup]").GetAttribute("colspan"));
        Assert.Contains("sticky", cut.Find("tbody tr").GetAttribute("style"));
        Assert.Equal(2, cut.FindAll("td.flag").Count);
        await cut.InvokeAsync(() => cut.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await cut.InvokeAsync(() => cut.Instance.PasteRangeAsync("5"));
        await cut.InvokeAsync(() => cut.Instance.GridFill(version, 1, 2));
        Assert.Equal(4, cut.Instance.PendingChanges);
        await cut.InvokeAsync(cut.Instance.UndoBatch);
        Assert.Equal(1, cut.Instance.PendingChanges);
        await cut.InvokeAsync(cut.Instance.RedoBatch);
        await cut.InvokeAsync(() => cut.Instance.PasteRangeAsync("!"));
        Assert.Single(cut.FindAll("td[aria-invalid=true]"));
        await cut.InvokeAsync(() => cut.Instance.GridSelectCells(version, 1, 2, 1, 2, true));
        Assert.Equal(2, cut.Instance.SelectedRanges.Count);
        Assert.Empty(batches);
        await cut.InvokeAsync(cut.Instance.CommitBatchAsync);
        Assert.Equal(4, Assert.Single(batches).Count);
        Assert.All(batches[0], e => Assert.Equal("5", e.Text));
        Assert.Equal(0, cut.Instance.PendingChanges);
        await cut.InvokeAsync(() => cut.Instance.PasteRangeAsync("7"));
        await cut.InvokeAsync(cut.Instance.CancelBatch);
        Assert.Equal("202", cut.Instance.CopyRange());
    }

    [Theory]
    [InlineData(false, "100px")]
    [InlineData(true, "auto")]
    public void Render_DisabledOrUnsupportedWidth_PreservesAllColumns(bool enabled, string width)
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
    public async Task Cut_StaleClipboard_OnlyClearsMatchingRange()
    {
        var batches = new List<IReadOnlyList<DataGridCellChange<int>>>();
        var cut = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1, 2 }).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowCellEditing, true).Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.CellsPasted, batches.Add));
        await cut.InvokeAsync(() => cut.Instance.SelectRangeAsync(new(0, 1, 1, 1)));
        int version = int.Parse(cut.Find("[data-range-version]").GetAttribute("data-range-version")!);
        await cut.InvokeAsync(() => cut.Instance.GridCutCells(version, "old"));
        Assert.Empty(batches);
        await cut.InvokeAsync(() => cut.Instance.GridCutCells(version, cut.Instance.CopyRange()));
        Assert.Equal(["", ""], Assert.Single(batches).Select(c => c.Text));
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

    [Fact]
    public async Task CommitBatchAsync_InvalidCells_RetainsDraftAndRevalidatesHistory()
    {
        var batches = new List<IReadOnlyList<DataGridCellChange<int>>>();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1, 2 }).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.ValidateCell, cell => cell.Text == "!" ? "Invalid" : null)
            .Add(g => g.CellsPasted, batches.Add));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("!\t!"));
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Empty(batches);
        Assert.Equal(2, grid.Instance.PendingCells.Count);
        Assert.Equal(2, grid.FindAll("td[aria-invalid=true] [role=alert]").Count);
        await grid.InvokeAsync(grid.Instance.UndoBatch);
        Assert.Null(grid.Instance.GetCellError(0, 1));
        await grid.InvokeAsync(grid.Instance.RedoBatch);
        Assert.Equal("Invalid", grid.Instance.GetCellError(0, 2));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("4\t5"));
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal(2, Assert.Single(batches).Count);
        Assert.Empty(grid.Instance.PendingCells);
        Assert.Empty(grid.FindAll("td[aria-invalid=true]"));
    }

    [Fact]
    public async Task GridViewportChanged_AdaptivePriority_PreservesLayoutAndExport()
    {
        RenderFragment columns = b =>
        {
            for (int i = 0; i < 4; i++)
            {
                var index = i;
                b.OpenComponent<OmniDataGridColumn<int>>(0);
                b.SetKey(i);
                b.AddAttribute(1, "PropertyName", $"C{i}");
                b.AddAttribute(2, "Title", $"C{i}");
                b.AddAttribute(3, "Property", (Func<int, object>)(x => x + index));
                b.AddAttribute(4, "Width", "220px");
                b.AddAttribute(5, "ResponsivePriority", 4 - i);
                if (i == 0) b.AddAttribute(6, "Frozen", FrozenPosition.Left);
                b.CloseComponent();
            }
        };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, columns).Add(g => g.Data, new[] { 1 }));
        await grid.Instance.GridViewportChanged(1, 0, 320);
        Assert.Equal("C0", Assert.Single(grid.FindAll("th[scope=col]")).TextContent.Trim());
        Assert.All(grid.Instance.CaptureViewState().Columns, column => Assert.True(column.Visible));
        var export = await grid.InvokeAsync(() => grid.Instance.GetExportTableAsync());
        Assert.Equal(4, export[0].Length);
        await grid.Instance.GridViewportChanged(1, 0, 768);
        Assert.Equal(new[] { "C0", "C2", "C3" }, grid.FindAll("th[scope=col]").Select(h => h.TextContent.Trim()));
        await grid.Instance.GridViewportChanged(1, 0, 1366);
        Assert.Equal(4, grid.FindAll("th[scope=col]").Count);
    }

    [Fact]
    public async Task CommitBatchAsync_ValidationThenConflict_RetainsValuesForRetry()
    {
        var calls = 0;
        var errors = new Dictionary<(int, int), string> { [(0, 1)] = "invalid" };
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1 }).Add(g => g.AllowCellRange, true).Add(g => g.AllowBatchEditing, true)
            .Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.ValidateBatchAsync, (_, _) => new(errors))
            .Add(g => g.CellsPasted, _ =>
            {
                if (++calls == 1) throw new GridBatchConflictException(0, 1, "conflict");
            }));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42"));
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal("invalid", grid.Instance.GetCellError(0, 1));
        Assert.Equal(0, calls);
        errors.Clear();
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal("conflict", grid.Instance.GetCellError(0, 1));
        Assert.Equal("42", Assert.Single(grid.Instance.PendingCells).Text);
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Empty(grid.Instance.PendingCells);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CommitBatchAsync_DisposedDuringValidation_CancelsAndSkipsSave(bool perCell)
    {
        var pending = new TaskCompletionSource<IReadOnlyDictionary<(int, int), string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken token = default;
        var saved = false;
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Columns, Columns())
            .Add(g => g.Data, new[] { 1 }).Add(g => g.AllowCellRange, true).Add(g => g.AllowBatchEditing, true)
            .Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.ValidateCellAsync, async (_, ct) =>
            {
                if (perCell)
                {
                    token = ct;
                    await pending.Task;
                }
                return null;
            })
            .Add(g => g.ValidateBatchAsync, (_, ct) => { token = ct; return new(pending.Task); })
            .Add(g => g.CellsPasted, _ => { saved = true; }));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42"));
        var save = grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        grid.Instance.Dispose();
        pending.SetResult(new Dictionary<(int, int), string>());
        await save;
        Assert.True(token.IsCancellationRequested);
        Assert.False(saved);
    }

    [Fact]
    public async Task GridFill_TwoSeeds_ExtendsSeriesAndSummarizesUniqueDraftValues()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.Columns, Columns()).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowMultipleRanges, true).Add(g => g.AllowBatchEditing, true)
            .Add(g => g.AllowFillHandle, true).Add(g => g.FillSeries, true).Add(g => g.ShowSelectionSummary, true)
            .Add(g => g.ValidatePaste, _ => null).Add(g => g.CellsPasted, _ => { }));
        var version = int.Parse(grid.Find(".omni-grid-scroller").GetAttribute("data-range-version")!);
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 2)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("2\t5"));
        await grid.InvokeAsync(() => grid.Instance.GridFill(version, 0, 4));
        await grid.InvokeAsync(() => grid.Instance.GridSelectCells(version, 0, 2, 0, 4, true));
        var summary = grid.Instance.GetSelectionSummary()!;
        Assert.Equal(new GridRangeSummary(4, 26, 2, 11), summary);
        Assert.Equal(6.5m, summary.Average);
        Assert.Contains("26", grid.Find(".omni-grid-summary").TextContent);
    }

    [Theory]
    [InlineData("2024-02-28", "2024-02-29", "2024-03-01")]
    [InlineData("2024-01-31", "2024-02-29", "2024-03-31")]
    [InlineData("2025-12", "2026-01", "2026-02")]
    [InlineData("dezembro", "janeiro", "fevereiro")]
    [InlineData("SKU-009", "SKU-011", "SKU-013")]
    [InlineData("A1", "B2", null)]
    public void Create_SeedPair_ExtendsRecognizedSeries(string first, string second, string? expected)
    {
        var sequence = GridFillSeries.Create(first, second, System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        Assert.Equal(expected, sequence?.Invoke(2));
    }

    [Fact]
    public async Task GridHistory_StaleVersion_IgnoresShortcutAndSupportsUndoRedo()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.Columns, Columns()).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.ValidatePaste, _ => null).Add(g => g.CellsPasted, _ => { }));
        int version = int.Parse(grid.Find(".omni-grid-scroller").GetAttribute("data-range-version")!);
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42"));
        await grid.InvokeAsync(() => grid.Instance.GridHistory(version - 1, false));
        Assert.Equal(1, grid.Instance.PendingChanges);
        await grid.InvokeAsync(() => grid.Instance.GridHistory(version, false));
        Assert.Equal(0, grid.Instance.PendingChanges);
        await grid.InvokeAsync(() => grid.Instance.GridHistory(version, true));
        Assert.Equal(1, grid.Instance.PendingChanges);
    }

    [Fact]
    public async Task CommitBatchAsync_CellRejected_PreservesDraftAndRetriesBeforeSaving()
    {
        int calls = 0, saves = 0;
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.Columns, Columns()).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.ValidateCellAsync, async (_, token) =>
            {
                await Task.Yield();
                token.ThrowIfCancellationRequested();
                return ++calls == 1 ? "conflict" : null;
            }).Add(g => g.CellsPasted, _ => { saves++; }));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42"));
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal("conflict", grid.Instance.GetCellError(0, 1));
        Assert.Equal(0, saves);
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal(1, saves);
        Assert.Equal(0, grid.Instance.PendingChanges);
    }

    [Theory]
    [InlineData(true, "42")]
    [InlineData(false, "10")]
    public async Task ResolveCellConflict_RebasedRow_UsesChoiceAndNewRevision(bool local, string expected)
    {
        int revision = 1;
        var requests = new List<GridBatchCommit<int>>();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.Columns, Columns(count: 4)).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.BatchVersionSelector, _ => revision)
            .Add(g => g.CommitProvider, (request, _) =>
            {
                requests.Add(request);
                return ValueTask.FromResult(requests.Count == 1
                    ? new GridBatchResult(GridBatchStatus.Conflict, Issues: [new(0, 1, "Conflict", "10", 3)])
                    : new GridBatchResult(GridBatchStatus.Committed));
            }));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42\t43"));
        revision++;
        await grid.InvokeAsync(grid.Instance.UndoBatch);
        await grid.InvokeAsync(grid.Instance.RedoBatch);
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal(1, Assert.Single(requests).Versions[0]);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ResolveCellConflict(0, 1, local)));
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal(3, requests.Last().Versions[0]);
        Assert.Equal(expected, requests.Last().Cells.Single(cell => cell.Column == 1).Text);
        Assert.Equal("43", requests.Last().Cells.Single(cell => cell.Column == 2).Text);
        Assert.Equal(0, grid.Instance.PendingChanges);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CommitBatchAsync_UnconfirmedWrite_BlocksConcurrentAndRepeatedSubmission(bool lostReply)
    {
        var gate = new TaskCompletionSource<GridBatchResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new List<Guid>();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1 })
            .Add(g => g.Columns, Columns(count: 3)).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.CommitProvider, (request, _) =>
            {
                calls.Add(request.OperationId);
                return new(gate.Task);
            }));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42"));
        var save = grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        grid.WaitForAssertion(() => Assert.Single(calls));
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        if (lostReply) gate.SetException(new IOException());
        else gate.SetResult(new(GridBatchStatus.Unknown));
        await save;
        await grid.InvokeAsync(grid.Instance.CancelBatch);
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal(1, grid.Instance.PendingChanges);
        Assert.Equal(Assert.Single(calls), grid.Instance.UnconfirmedOperation);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.ReconcileBatch(Guid.NewGuid(), true)));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ReconcileBatch(calls[0], true)));
        Assert.Equal(0, grid.Instance.PendingChanges);
    }

    [Fact]
    public async Task NavigateToErrorAsync_RowAndCellErrors_SelectsCorrectPendingCoordinate()
    {
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1, 2 })
            .Add(g => g.Columns, Columns(count: 4)).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.CommitProvider, (_, _) => ValueTask.FromResult(new GridBatchResult(
                GridBatchStatus.Rejected, "Check plan", [new(0, null, "Row"), new(1, 2, "Cell")]))));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42\t43\n44\t45"));
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal("Row", grid.Instance.GetCellError(0, 1));
        Assert.Equal("Cell", grid.Instance.GetCellError(1, 2));
        Assert.False(await grid.InvokeAsync(() => grid.Instance.NavigateToErrorAsync(0, 0)));
        Assert.True(await grid.InvokeAsync(() => grid.Instance.NavigateToErrorAsync(1, 2)));
        Assert.Equal("45", grid.Instance.CopyRange());
        Assert.Equal(2, grid.FindAll(".omni-grid-issues button").Count);
        Assert.Equal(4, grid.Instance.PendingChanges);
    }

    [Fact]
    public async Task CommitProvider_DisposeDuringWrite_CancelsAndDiscardsLateReply()
    {
        var gate = new TaskCompletionSource<GridBatchResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken captured = default;
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1 })
            .Add(g => g.Columns, Columns(count: 3)).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.CommitProvider, (_, token) =>
            {
                captured = token;
                return new(gate.Task);
            }));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42"));
        var instance = grid.Instance;
        var save = grid.InvokeAsync(instance.CommitBatchAsync);
        grid.WaitForAssertion(() => Assert.True(captured.CanBeCanceled));
        instance.Dispose();
        Assert.True(captured.IsCancellationRequested);
        gate.SetResult(new(GridBatchStatus.Unknown));
        await save;
        Assert.Null(instance.UnconfirmedOperation);
    }

    [Fact]
    public async Task CommitProvider_KnownFailureThenUnknown_ReconcilesBeforeRetryWithFreshId()
    {
        var ids = new List<Guid>();
        var grid = Render<OmniDataGrid<int>>(p => p.Add(g => g.Data, new[] { 1 })
            .Add(g => g.Columns, Columns(count: 3)).Add(g => g.AllowCellRange, true)
            .Add(g => g.AllowBatchEditing, true).Add(g => g.ValidatePaste, _ => null)
            .Add(g => g.CommitProvider, (request, _) =>
            {
                ids.Add(request.OperationId);
                return ValueTask.FromResult(new GridBatchResult(ids.Count switch
                {
                    1 => GridBatchStatus.Unavailable,
                    2 => GridBatchStatus.Unknown,
                    _ => GridBatchStatus.Committed
                }));
            }));
        await grid.InvokeAsync(() => grid.Instance.SelectRangeAsync(new(0, 1, 0, 1)));
        await grid.InvokeAsync(() => grid.Instance.PasteRangeAsync("42"));
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Null(grid.Instance.UnconfirmedOperation);
        Assert.Equal(1, grid.Instance.PendingChanges);
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ReconcileBatch(ids[1], false)));
        Assert.Equal(1, grid.Instance.PendingChanges);
        await grid.InvokeAsync(grid.Instance.CommitBatchAsync);
        Assert.Equal(3, ids.Distinct().Count());
        Assert.Equal(0, grid.Instance.PendingChanges);
    }
}
