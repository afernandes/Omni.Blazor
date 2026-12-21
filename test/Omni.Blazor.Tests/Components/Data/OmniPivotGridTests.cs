using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Reporting;
using Omni.Blazor.Spreadsheet;

namespace Omni.Blazor.Tests.Components.Data;

/// <summary>
/// Behavioural contract for <see cref="OmniPivotGrid{TItem}"/>: cross-tab
/// aggregation, nested rows (rowspan), nested columns, multiple measures, row /
/// column / grand totals, drill-down, and the cross-cutting splat.
/// </summary>
public class OmniPivotGridTests : TestContextBase
{
    public record Sale(string Category, string Region, int Year, decimal Amount, int Qty);

    private static readonly Sale[] Sales =
    {
        new("Food",  "North", 2024, 100m, 2),
        new("Food",  "South", 2024,  50m, 1),
        new("Food",  "North", 2025, 200m, 4),
        new("Drink", "North", 2024,  30m, 3),
    };

    private static RenderFragment PivotRows(params string[] props) => b =>
    {

        foreach (var p in props)
        {
            b.OpenComponent<OmniPivotRow<Sale>>(0);
            b.AddAttribute(1, nameof(OmniPivotRow<Sale>.Value), Selector(p));
            b.CloseComponent();
        }
    };

    private static RenderFragment PivotCols(params string[] props) => b =>
    {

        foreach (var p in props)
        {
            b.OpenComponent<OmniPivotColumn<Sale>>(0);
            b.AddAttribute(1, nameof(OmniPivotColumn<Sale>.Value), Selector(p));
            b.CloseComponent();
        }
    };

    private static RenderFragment PivotVals(params (string prop, AggregateFunction agg)[] vals) => b =>
    {

        foreach (var (prop, agg) in vals)
        {
            b.OpenComponent<OmniPivotValue<Sale>>(0);
            b.AddAttribute(1, nameof(OmniPivotValue<Sale>.Value), Selector(prop));
            b.AddAttribute(2, nameof(OmniPivotValue<Sale>.Aggregate), agg);
            b.AddAttribute(3, nameof(OmniPivotValue<Sale>.FormatString), "{0:0}");
            b.CloseComponent();
        }
    };

    private static Func<Sale, object?> Selector(string property) => property switch
    {
        nameof(Sale.Category) => static sale => sale.Category,
        nameof(Sale.Region) => static sale => sale.Region,
        nameof(Sale.Year) => static sale => sale.Year,
        nameof(Sale.Amount) => static sale => sale.Amount,
        nameof(Sale.Qty) => static sale => sale.Qty,
        _ => throw new ArgumentOutOfRangeException(nameof(property))
    };

    private IRenderedComponent<OmniPivotGrid<Sale>> RenderPivot(
        RenderFragment rows, RenderFragment cols, RenderFragment vals,
        Action<ComponentParameterCollectionBuilder<OmniPivotGrid<Sale>>>? extra = null,
        Sale[]? data = null)
        => Render<OmniPivotGrid<Sale>>(p =>
        {
            p.Add(g => g.Data, data ?? Sales);
            p.Add(g => g.Rows, rows);
            p.Add(g => g.Columns, cols);
            p.Add(g => g.Values, vals);
            extra?.Invoke(p);
        });

    [Fact]
    public void MoveAxisAsync_RotatesDimensions_PreservesTotalsAndLastRow()
    {
        var grid = Render<OmniPivotGrid<Sale>>(p => p.Add(g => g.Data, Sales)
            .Add(g => g.AllowConfiguration, true).Add(g => g.ShowColumnTotals, true).Add(g => g.ShowRowTotals, true)
            .Add(g => g.Rows, PivotRows(nameof(Sale.Category))).Add(g => g.Columns, PivotCols(nameof(Sale.Year)))
            .Add(g => g.Values, PivotVals((nameof(Sale.Amount), AggregateFunction.Sum))));
        Assert.True(grid.FindAll(".omni-pivot-move")[0].HasAttribute("disabled"));
        grid.FindAll(".omni-pivot-move")[1].Click();
        grid.FindAll(".omni-pivot-move")[0].Click();
        Assert.Contains("2024", grid.Find(".omni-pivot-row-head").TextContent);
        Assert.Contains("Food", grid.Find("thead").TextContent);
        Assert.Contains("380", grid.Find("table").TextContent);
        Assert.True(grid.FindAll(".omni-pivot-move")[1].HasAttribute("disabled"));
    }

    [Fact]
    public void MoveAxisAsync_RemotePivot_SendsChangedAxesWithinRequestLimits()
    {
        PivotAggregateRequest? request = null;
        var grid = Render<OmniPivotGrid<Sale>>(p => p.Add(g => g.AllowConfiguration, true)
            .Add(g => g.Rows, PivotRows(nameof(Sale.Category))).Add(g => g.Columns, PivotCols(nameof(Sale.Year)))
            .Add(g => g.Values, PivotVals((nameof(Sale.Amount), AggregateFunction.Sum)))
            .Add(g => g.MaxCells, 123).Add(g => g.AggregateProvider, (query, _) =>
            {
                request = query;
                return ValueTask.FromResult(new PivotAggregatePage([], [], 0));
            }));
        grid.FindAll(".omni-pivot-move")[1].Click();
        Assert.Equal(123, request!.MaxCells);
        Assert.Equal(2, request.Configuration!.Rows.Count);
        Assert.Empty(request.Configuration.Columns);
        Assert.Single(request.Configuration.Measures);
    }

    [Fact]
    public async Task ConfigureFields_FilterSortAndMeasureToggle_RebuildsLocalMatrix()
    {
        var grid = Render<OmniPivotGrid<Sale>>(p => p.Add(g => g.Data, Sales)
            .Add(g => g.AllowConfiguration, true)
            .Add(g => g.Rows, PivotRows(nameof(Sale.Category)))
            .Add(g => g.Values, PivotVals((nameof(Sale.Amount), AggregateFunction.Sum), (nameof(Sale.Qty), AggregateFunction.Sum))));
        Assert.Contains("Drink", grid.Find(".omni-pivot-row-head").TextContent);
        await grid.InvokeAsync(() => grid.FindComponent<OmniSelect<int>>().Instance.ValueChanged.InvokeAsync(-1));
        Assert.Contains("Food", grid.Find(".omni-pivot-row-head").TextContent);
        await grid.InvokeAsync(() => grid.FindComponents<OmniCheckBox>()[2].Instance.ValueChanged.InvokeAsync(false));
        await grid.InvokeAsync(() => grid.FindComponent<OmniTextBox>().Instance.ValueChanged.InvokeAsync("Drink"));
        var row = Assert.Single(grid.FindAll(".omni-pivot-row"));
        Assert.Contains("Drink", row.TextContent);
        Assert.Contains("30", row.TextContent);
        Assert.True(grid.FindComponents<OmniCheckBox>()[1].Instance.Disabled);
    }

    [Fact]
    public void Aggregate_EqualDecimalsGroupedByScale_PreservesEachOccurrence()
    {
        RenderFragment rows = builder =>
        {
            builder.OpenComponent<OmniPivotRow<decimal>>(0);
            builder.AddAttribute(1, "Value", (Func<decimal, object?>)(value => value.Scale));
            builder.CloseComponent();
        };
        RenderFragment values = builder =>
        {
            builder.OpenComponent<OmniPivotValue<decimal>>(0);
            builder.AddAttribute(1, "Value", (Func<decimal, object?>)(value => value));
            builder.AddAttribute(2, "FormatString", "{0:0}");
            builder.CloseComponent();
        };
        var cut = Render<OmniPivotGrid<decimal>>(p => p
            .Add(g => g.Data, new[] { 1.0m, 1.00m, 1.00m })
            .Add(g => g.Rows, rows)
            .Add(g => g.Values, values));
        var body = cut.FindAll("tbody.omni-pivot-body tr");
        Assert.Equal(2, body.Count);
        Assert.Equal("1", CellText(body[0].QuerySelector("td.omni-pivot-value")!));
        Assert.Equal("2", CellText(body[1].QuerySelector("td.omni-pivot-value")!));
    }

    [Fact]
    public void ToggleRow_PathsWithSeparators_CollapsesOnlyRequestedBranch()
    {
        Sale[] sales =
        [
            new("A|B", "C", 2024, 1m, 1), new("A|B", "C", 2025, 2m, 1),
            new("A", "B|C", 2024, 3m, 1), new("A", "B|C", 2025, 4m, 1)
        ];
        var cut = RenderPivot(PivotRows("Category", "Region", "Year"), PivotCols(),
            PivotVals(("Amount", AggregateFunction.Sum)), data: sales);

        var group = cut.FindAll(".omni-pivot-row-head").Single(c => CellText(c) == "C");
        group.QuerySelector("button")!.Click();

        Assert.Equal(3, cut.FindAll("tbody.omni-pivot-body tr").Count);
        Assert.Single(cut.FindAll("button[aria-expanded=false]"));
    }

    [Fact]
    public void Aggregate_ManyRowsWithTotals_ProjectsEachMeasureOnce()
    {
        var calls = 0;
        var sales = Enumerable.Range(0, 10000)
            .Select(i => new Sale($"Group {i % 20}", "East", 2024 + i % 3, 0.01m, 1)).ToArray();
        RenderFragment measures = builder =>
        {
            builder.OpenComponent<OmniPivotValue<Sale>>(0);
            builder.AddAttribute(1, "Value", (Func<Sale, object?>)(sale =>
            {
                calls++;
                return sale.Amount;
            }));
            builder.AddAttribute(2, "FormatString", "{0:0}");
            builder.CloseComponent();
        };
        var cut = RenderPivot(PivotRows("Category"), PivotCols("Year"), measures,
            p => p.Add(g => g.ShowColumnTotals, true).Add(g => g.ShowRowTotals, true), sales);
        Assert.Equal(sales.Length, calls);
        Assert.Contains("100", cut.Find("tfoot").TextContent);
    }

    private static string CellText(IElement el) => el.TextContent.Trim();

    // ─── Cross-cutting ────────────────────────────────────────────────────

    [Fact]
    public void Renders_root_and_table()
    {
        var cut = RenderPivot(PivotRows("Category"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)));
        Assert.NotNull(cut.Find("div.omni-pivot"));
        Assert.NotNull(cut.Find("table.omni-pivot-table"));
    }

    [Fact]
    public void Appends_Class_and_splats_attributes()
    {
        var cut = RenderPivot(PivotRows("Category"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)),
            p => p.Add(g => g.Class, "my-pivot").AddUnmatched("data-testid", "pv1"));
        var root = cut.Find("div.omni-pivot");
        Assert.Contains("my-pivot", root.ClassName);
        Assert.Equal("pv1", root.GetAttribute("data-testid"));
    }

    // ─── Aggregation ──────────────────────────────────────────────────────

    [Fact]
    public void Computes_cell_aggregates()
    {
        var cut = RenderPivot(PivotRows("Category"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)));
        var bodyRows = cut.FindAll("tbody.omni-pivot-body tr");
        Assert.Equal(2, bodyRows.Count); // Drink, Food (sorted)

        // Row order: Drink, Food. Cols: 2024, 2025.
        var foodRow = bodyRows[1];
        Assert.Contains("Food", CellText(foodRow.QuerySelector("td.omni-pivot-row-head")!));
        var cells = foodRow.QuerySelectorAll("td.omni-pivot-value");
        Assert.Equal("150", CellText(cells[0])); // Food × 2024 = 100 + 50
        Assert.Equal("200", CellText(cells[1])); // Food × 2025 = 200

        var drinkCells = bodyRows[0].QuerySelectorAll("td.omni-pivot-value");
        Assert.Equal("30", CellText(drinkCells[0]));  // Drink × 2024 = 30
        Assert.Equal("", CellText(drinkCells[1]));     // Drink × 2025 = none
    }

    [Fact]
    public void Count_aggregate_counts_rows()
    {
        var cut = RenderPivot(PivotRows("Category"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Count)));
        var foodCells = cut.FindAll("tbody.omni-pivot-body tr")[1].QuerySelectorAll("td.omni-pivot-value");
        Assert.Equal("2", CellText(foodCells[0])); // Food × 2024 → 2 rows
    }

    // ─── Totals ───────────────────────────────────────────────────────────

    [Fact]
    public void Row_totals_aggregate_across_columns()
    {
        var cut = RenderPivot(PivotRows("Category"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)),
            p => p.Add(g => g.ShowRowTotals, true));
        var foodTotal = cut.FindAll("tbody.omni-pivot-body tr")[1].QuerySelectorAll("td.omni-pivot-total-cell");
        Assert.Equal("350", CellText(foodTotal[0])); // 100 + 50 + 200
    }

    [Fact]
    public void Column_totals_and_grand_total()
    {
        var cut = RenderPivot(PivotRows("Category"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)),
            p => p.Add(g => g.ShowColumnTotals, true).Add(g => g.ShowRowTotals, true));
        var footCells = cut.FindAll("tfoot td.omni-pivot-foot-cell");
        Assert.Equal("180", CellText(footCells[0])); // 2024 = 100+50+30
        Assert.Equal("200", CellText(footCells[1])); // 2025 = 200
        var grand = cut.Find("tfoot td.omni-pivot-foot-grand");
        Assert.Equal("380", CellText(grand)); // 180 + 200
    }

    // ─── Nesting ──────────────────────────────────────────────────────────

    [Fact]
    public void Nested_rows_merge_parent_with_rowspan()
    {
        var cut = RenderPivot(PivotRows("Category", "Region"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)));
        // Food appears under North + South → its category header cell spans 2 rows.
        var foodHeader = cut.FindAll("td.omni-pivot-row-head")
            .First(c => CellText(c) == "Food");
        Assert.Equal("2", foodHeader.GetAttribute("rowspan"));
    }

    [Fact]
    public void Multiple_values_render_a_cell_per_value_per_column()
    {
        var cut = RenderPivot(PivotRows("Category"), PivotCols("Year"),
            PivotVals(("Amount", AggregateFunction.Sum), ("Qty", AggregateFunction.Sum)));
        // 2 column leaves × 2 values = 4 value cells per row.
        var foodCells = cut.FindAll("tbody.omni-pivot-body tr")[1].QuerySelectorAll("td.omni-pivot-value");
        Assert.Equal(4, foodCells.Length);
    }

    // ─── Drill-down ───────────────────────────────────────────────────────

    [Fact]
    public void Collapsing_a_row_group_reduces_visible_rows()
    {
        var cut = RenderPivot(PivotRows("Category", "Region"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)));
        // Leaves: Drink/North, Food/North, Food/South → 3 rows.
        Assert.Equal(3, cut.FindAll("tbody.omni-pivot-body tr").Count);

        // Collapse the "Food" group (its toggle button).
        var foodCell = cut.FindAll("td.omni-pivot-row-head").First(c => CellText(c) == "Food");
        foodCell.QuerySelector("button.omni-pivot-toggle")!.Click();

        // Food collapses into one subtotal row → Drink/North + Food = 2 rows.
        Assert.Equal(2, cut.FindAll("tbody.omni-pivot-body tr").Count);
    }

    // ─── Empty ────────────────────────────────────────────────────────────

    [Fact]
    public void Shows_empty_state_without_data()
    {
        var cut = RenderPivot(PivotRows("Category"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)),
            data: System.Array.Empty<Sale>());
        Assert.NotNull(cut.Find(".omni-pivot-empty"));
        Assert.Empty(cut.FindAll("table.omni-pivot-table"));
    }

    [Fact]
    public void DropDimensionAsync_MoveAndRepeat_ProtectsLastRowAndPreservesTotal()
    {
        var grid = RenderPivot(PivotRows(nameof(Sale.Category)), PivotCols(nameof(Sale.Year)),
            PivotVals((nameof(Sale.Amount), AggregateFunction.Sum)), p => p.Add(g => g.AllowConfiguration, true)
                .Add(g => g.ShowColumnTotals, true).Add(g => g.ShowRowTotals, true));
        grid.Find("[data-axis=rows] span").DragStart();
        grid.Find("[data-axis=columns]").Drop();
        Assert.Single(grid.FindAll("[data-axis=rows] span"));
        grid.Find("[data-axis=columns] span").DragStart();
        grid.Find("[data-axis=rows]").Drop();
        grid.Find("[data-axis=columns]").Drop();
        Assert.Equal(2, grid.FindAll("[data-axis=rows] span").Count);
        Assert.Empty(grid.FindAll("[data-axis=columns] span"));
        Assert.Contains("380", grid.Find("table").TextContent);
    }

    [Fact]
    public async Task ApplyLayoutAsync_ChangedOrderAndAggregation_RestoresOnlyValidLayouts()
    {
        var grid = RenderPivot(PivotRows(nameof(Sale.Category), nameof(Sale.Region)), PivotCols(nameof(Sale.Year)),
            PivotVals((nameof(Sale.Amount), AggregateFunction.Sum)), p => p.Add(g => g.AllowConfiguration, true)
                .Add(g => g.ShowColumnTotals, true).Add(g => g.ShowRowTotals, true));
        var original = grid.Instance.CaptureLayout();
        grid.Find(".omni-pivot-later").Click();
        var select = grid.FindComponent<OmniSelect<AggregateFunction>>();
        await grid.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(AggregateFunction.Count));
        var changed = grid.Instance.CaptureLayout();
        Assert.Equal(original.Rows.Reverse(), changed.Rows);
        Assert.Equal(AggregateFunction.Count, Assert.Single(changed.Aggregates));
        Assert.DoesNotContain("380", grid.Find("table").TextContent);
        Assert.False(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(original with { Rows = ["unknown"] })));
        Assert.Equal(changed.Rows, grid.Instance.CaptureLayout().Rows);
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(original)));
        Assert.Contains("380", grid.Find("table").TextContent);
    }

    [Fact]
    public async Task ShowChart_MeasureAndAggregationChange_UsesCurrentRowTotals()
    {
        var grid = RenderPivot(PivotRows("Category"), PivotCols("Year"),
            PivotVals(("Amount", AggregateFunction.Sum), ("Amount", AggregateFunction.Count)),
            p => p.Add(g => g.ShowChart, true).Add(g => g.AllowConfiguration, true));
        double Sum() => grid.FindComponent<OmniChart>().Instance.Series.Single().Points.Sum(p => p.Value);
        Assert.Equal(380d, Sum());
        var selector = grid.FindComponents<OmniSelect<int>>().Single(x => x.Instance.Items!.SequenceEqual(new[] { 0, 1 }));
        await grid.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync(1));
        Assert.Equal(4d, Sum());
        await grid.InvokeAsync(() => selector.Instance.ValueChanged.InvokeAsync(0));
        Assert.Equal(380d, Sum());
        await grid.InvokeAsync(() => grid.FindComponents<OmniSelect<AggregateFunction>>()[0]
            .Instance.ValueChanged.InvokeAsync(AggregateFunction.Count));
        Assert.Equal(4d, Sum());
    }

    [Fact]
    public void ShowChart_ManyGroups_PagesWithoutChangingTable()
    {
        var grid = RenderPivot(PivotRows("Category"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)),
            p => p.Add(g => g.ShowChart, true),
            Enumerable.Range(1, 13).Select(i => new Sale($"Group {i}", "North", 2025, 5m, 1)).ToArray());
        Assert.Equal(12, grid.FindComponent<OmniChart>().Instance.Series.Single().Points.Count());
        grid.FindAll(".omni-pivot-chart button").Last().Click();
        Assert.Single(grid.FindComponent<OmniChart>().Instance.Series.Single().Points);
        Assert.Equal(13, grid.FindAll(".omni-pivot-row").Count);
    }

    [Fact]
    public async Task ShowChart_RemoteMeasure_UsesCurrentPageAndPassesDetailKeys()
    {
        PivotDrillThrough<Sale>? detail = null;
        var grid = Render<OmniPivotGrid<Sale>>(p => p.Add(g => g.ShowChart, true)
            .Add(g => g.DrillThrough, value => { detail = value; })
            .Add(g => g.AggregateProvider, (_, _) => ValueTask.FromResult(new PivotAggregatePage(
                [new("a", "First"), new("b", "Second")],
                [new("x", "North", [null, 10m]), new("y", "South", [20m, 30m])], 2))));
        Assert.Equal(20d, grid.FindComponent<OmniChart>().Instance.Series.Single().Points.Single().Value);
        await grid.InvokeAsync(() => grid.FindComponent<OmniSelect<int>>().Instance.ValueChanged.InvokeAsync(1));
        Assert.Equal(40d, grid.FindComponent<OmniChart>().Instance.Series.Single().Points.Sum(x => x.Value));
        grid.Find(".omni-pivot-detail").Click();
        Assert.Equal("x", detail!.RowId);
        Assert.Equal("b", detail.ColumnId);
        Assert.Equal(10m, detail.Value);
        Assert.Empty(detail.Records);
    }

    [Fact]
    public void DrillThrough_LocalIntersection_RetainsDuplicateSourceOccurrences()
    {
        PivotDrillThrough<Sale>? detail = null;
        var grid = RenderPivot(PivotRows("Category"), PivotCols("Year"), PivotVals(("Amount", AggregateFunction.Sum)),
            p => p.Add(g => g.AllowConfiguration, true).Add(g => g.DrillThrough, value => { detail = value; }), [Sales[0], Sales[0], Sales[2], Sales[3]]);
        grid.FindAll(".omni-pivot-row").Single(row => row.TextContent.Contains("Food"))
            .QuerySelector(".omni-pivot-detail")!.Click();
        Assert.Equal("Food", detail!.Row);
        Assert.Single(detail.Configuration!.Rows);
        Assert.Equal("2024", detail.Column);
        Assert.Equal(new[] { Sales[0], Sales[0] }, detail.Records);
        Assert.Equal(detail.Records.Sum(item => item.Amount), detail.Value);
    }

    [Fact]
    public void ResetConfigurationAsync_AfterRotation_RestoresDeclaredAxes()
    {
        var grid = RenderPivot(PivotRows("Category"), PivotCols("Year"),
            PivotVals(("Amount", AggregateFunction.Sum)), p => p.Add(g => g.AllowConfiguration, true));
        var original = grid.Instance.CaptureLayout();
        grid.Find("[data-axis=columns] span").DragStart();
        grid.Find("[data-axis=rows]").Drop();
        Assert.Empty(grid.Instance.CaptureLayout().Columns);
        grid.Find(".omni-pivot-reset").Click();
        Assert.Equal(original.Columns, grid.Instance.CaptureLayout().Columns);
    }

    [Fact]
    public void DropMeasureAsync_SwapsMeasures_RejectsDimensionAsMeasure()
    {
        var grid = RenderPivot(PivotRows("Category"), PivotCols("Year"),
            PivotVals(("Amount", AggregateFunction.Sum), ("Qty", AggregateFunction.Max)), p => p.Add(g => g.AllowConfiguration, true));
        grid.Find("[data-axis=values] span").DragStart();
        grid.FindAll("[data-axis=values] span")[1].Drop();
        grid.Find("[data-axis=columns] span").DragStart();
        grid.Find("[data-axis=values] span").Drop();
        Assert.Single(grid.Instance.CaptureLayout().Columns);
        Assert.Equal(AggregateFunction.Max, grid.Instance.CaptureLayout().Aggregates[0]);
    }

    [Fact]
    public async Task SelectMembersAsync_FilterAxis_RecalculatesAndRestoresMultipleMembers()
    {
        var grid = RenderPivot(PivotRows("Category"), PivotCols("Year"),
            PivotVals(("Amount", AggregateFunction.Sum)), p => p.Add(g => g.AllowConfiguration, true)
                .Add(g => g.ShowColumnTotals, true));
        grid.Find("[data-axis=columns] span").DragStart();
        grid.Find("[data-axis=filters]").Drop();
        var select = grid.FindComponent<OmniMultiSelect<string>>();
        await grid.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(["2024"]));
        var saved = grid.Instance.CaptureLayout();
        Assert.Equal("180", grid.Find("tfoot td").TextContent);
        await grid.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(["2024", "2025"]));
        Assert.Equal("380", grid.Find("tfoot td").TextContent);
        grid.Find(".omni-pivot-reset").Click();
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(saved)));
        Assert.Equal("180", grid.Find("tfoot td").TextContent);
    }

    [Fact]
    public async Task ApplyLayoutAsync_GroupAverage_WeightsSourceRecordsAndTogglesTotals()
    {
        var grid = RenderPivot(PivotRows("Category", "Region"), PivotCols("Year"),
            PivotVals(("Amount", AggregateFunction.Average)), p => p.Add(g => g.AllowConfiguration, true));
        var layout = grid.Instance.CaptureLayout() with { Subtotals = true, RowTotals = true, ColumnTotals = true };
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(layout)));
        Assert.Contains(grid.FindAll(".omni-pivot-subtotal"), x => x.TextContent.Contains("117"));
        Assert.NotEmpty(grid.FindAll("tfoot"));
        grid.Find(".omni-pivot-reset").Click();
        Assert.Empty(grid.FindAll("tfoot, .omni-pivot-subtotal"));
    }

    [Fact]
    public async Task ImportLayoutJsonAsync_SharedLayout_ValidatesBeforeChangingState()
    {
        var grid = RenderPivot(PivotRows("Category"), PivotCols("Year"),
            PivotVals(("Amount", AggregateFunction.Sum)), p => p.Add(g => g.AllowConfiguration, true));
        grid.Find(".omni-pivot-filter-axis").Click();
        var json = grid.Instance.ExportLayoutJson();
        Assert.DoesNotContain("Food", json);
        grid.Find(".omni-pivot-reset").Click();
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ImportLayoutJsonAsync(json)));
        Assert.Single(grid.Instance.CaptureLayout().Filters);
        foreach (var invalid in new[] { "{", "{}", new string('a', 65537), json.Replace("\"filters\":", "\"filters\":null,\"other\":") })
            Assert.False(await grid.InvokeAsync(() => grid.Instance.ImportLayoutJsonAsync(invalid)));
        Assert.Equal(json, grid.Instance.ExportLayoutJson());
    }

    [Fact]
    public async Task GetExportTable_DynamicAxes_WritesTypedTotalsToXlsxAndPdf()
    {
        var grid = RenderPivot(PivotRows("Category", "Region"), PivotCols("Year"),
            PivotVals(("Amount", AggregateFunction.Sum)), p => p.Add(g => g.AllowConfiguration, true)
                .Add(g => g.ShowRowTotals, true).Add(g => g.ShowColumnTotals, true));
        var layout = grid.Instance.CaptureLayout() with { Subtotals = true };
        Assert.True(await grid.InvokeAsync(() => grid.Instance.ApplyLayoutAsync(layout)));
        var token = Xunit.TestContext.Current.CancellationToken;
        var table = grid.Instance.GetExportTable(cancellationToken: token);
        Assert.Equal(380m, table[^1][^2]);
        Assert.Equal(350m, table[2][^1]);
        Assert.Equal("Food", table[3][0]);
        Assert.Contains("2025", table[0][3]!.ToString());
        Assert.Throws<InvalidOperationException>(() => grid.Instance.GetExportTable(3, token));
        using var stream = new MemoryStream();
        await grid.InvokeAsync(() => grid.Instance.ExportXlsxAsync(stream, token));
        stream.Position = 0;
        using var archive = new System.IO.Compression.ZipArchive(stream);
        using var reader = new StreamReader(archive.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        var xml = await reader.ReadToEndAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.Contains("<v>380</v>", xml);
        Assert.Contains("2025", xml);
        using var pdf = new MemoryStream();
        await grid.InvokeAsync(() => grid.Instance.ExportPdfAsync(pdf, new GridPdfOptions("Sales"), token));
        var content = System.Text.Encoding.ASCII.GetString(pdf.ToArray());
        Assert.StartsWith("%PDF", content);
        Assert.Contains(Convert.ToHexString("380"u8), content);
    }
}
