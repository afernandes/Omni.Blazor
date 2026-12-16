using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Display;

/// <summary>
/// Behavioural contract for <see cref="OmniChart"/>: renders SVG host, applies
/// width/height, and supports the cross-cutting splat.
/// </summary>
public class OmniChartTests : TestContextBase
{
    [Fact]
    public void Render_DadosAlternativos_ExpoeTodosOsPontosCodificadosENavegaveis()
    {
        var series = SampleLine();
        series.Title = "<script>unsafe</script>";
        var view = Render<OmniChart>(p => p.Add(x => x.Series, new[] { series }));
        Assert.Equal(3, view.FindAll("details tbody tr[tabindex='-1']").Count);
        Assert.Equal(series.Title, view.Find("caption").TextContent);
        Assert.Empty(view.FindAll("script"));
        view.Render(p => p.Add(x => x.ShowDataTable, false));
        Assert.Empty(view.FindAll("details"));
    }

    [Fact]
    public void Render_PontoRepetidoEmSequenciaDePassagemUnica_PreservaAmbasAsOcorrencias()
    {
        int reads = 0;
        var repeated = new ChartDataPoint { Category = "A", Value = 4 };

        IEnumerable<ChartDataPoint> ReadPoints()
        {
            Assert.Equal(1, ++reads);
            yield return repeated;
            yield return repeated;
        }

        var series = new ChartSeries { Points = ReadPoints() };
        var view = Render<OmniChart>(parameters => parameters.Add(chart => chart.Series, new[] { series }));

        Assert.Equal(2, view.FindAll("details tbody tr").Count);
        Assert.Empty(view.FindAll("details tbody [tabindex='0']"));
    }

    [Theory]
    [InlineData(null, null, "Sales, Cash flow")]
    [InlineData("  ", "Report", "Report")]
    [InlineData("Custom", "Report", "Custom")]
    public void Render_NamedSeries_RespectsAccessibleNamePriority(string? label, string? title, string expected)
    {
        var second = SampleLine();
        second.Title = "Cash flow";
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleLine(), second })
            .Add(c => c.Title, title)
            .Add(c => c.AriaLabel, label));

        Assert.Equal(expected, cut.Find("svg.omni-chart-svg").GetAttribute("aria-label"));
    }

    private static ChartSeries SampleLine() => new()
    {
        Title = "Sales",
        Type = ChartSeriesType.Line,
        Points = new[]
        {
            new ChartDataPoint { Category = "Jan", Value = 10 },
            new ChartDataPoint { Category = "Feb", Value = 20 },
            new ChartDataPoint { Category = "Mar", Value = 15 },
        }
    };

    private static ChartSeries SampleWaterfall() => new()
    {
        Title = "Cash flow",
        Type = ChartSeriesType.Waterfall,
        Points = new[]
        {
            new ChartDataPoint { Category = "Start", Value = 100, IsTotal = true },
            new ChartDataPoint { Category = "Gain",  Value =  40 },
            new ChartDataPoint { Category = "Loss",  Value = -25 },
            new ChartDataPoint { Category = "End",   Value = 115, IsTotal = true },
        }
    };

    [Fact]
    public void Renders_default_chart_root_and_svg()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleLine() }));

        var root = cut.Find("div.omni-chart");
        Assert.Contains("omni-chart", root.ClassName);
        Assert.NotNull(cut.Find("svg.omni-chart-svg"));
    }

    [Fact]
    public void Appends_consumer_Class_to_root()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleLine() })
            .Add(c => c.Class, "my-chart"));

        Assert.Contains("my-chart", cut.Find("div.omni-chart").ClassName);
    }

    [Fact]
    public void Width_height_applied_via_inline_style()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleLine() })
            .Add(c => c.Width, "400px")
            .Add(c => c.Height, "120px"));

        var style = cut.Find("div.omni-chart").GetAttribute("style") ?? string.Empty;
        Assert.Contains("width:400px", style);
        Assert.Contains("height:120px", style);
    }

    [Fact]
    public void Forwards_consumer_Style_concatenated_with_size()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleLine() })
            .Add(c => c.Style, "border: 1px solid red"));

        var style = cut.Find("div.omni-chart").GetAttribute("style") ?? string.Empty;
        Assert.Contains("border: 1px solid red", style);
    }

    [Fact]
    public void Splats_unmatched_Attributes_onto_root()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleLine() })
            .AddUnmatched("data-testid", "chart1"));

        Assert.Equal("chart1", cut.Find("div.omni-chart").GetAttribute("data-testid"));
    }

    // ─── ParameterState change-detection contract ─────────────────────────

    [Fact]
    public void RecomputeFromSeries_runs_on_initial_render()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleLine() }));

        // _series filter + _categories derive populated by first detect.
        Assert.Single(cut.Instance._series);
        Assert.Equal(3, cut.Instance._categories.Length);
    }

    [Fact]
    public void RecomputeFromSeries_does_NOT_run_when_unrelated_parameter_changes()
    {
        var seriesArr = new[] { SampleLine() };
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, seriesArr));

        var seriesBefore = cut.Instance._series;
        var catsBefore = cut.Instance._categories;

        cut.Render(p => p.Add(c => c.Class, "new-class"));

        // Same list/array instances — RecomputeFromSeries() never ran.
        Assert.Same(seriesBefore, cut.Instance._series);
        Assert.Same(catsBefore, cut.Instance._categories);
    }

    [Fact]
    public void RecomputeFromSeries_runs_again_when_Series_reference_changes()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleLine() }));

        var seriesBefore = cut.Instance._series;

        var newSeries = new ChartSeries
        {
            Title = "Other",
            Type = ChartSeriesType.Column,
            Points = new[]
            {
                new ChartDataPoint { Category = "Q1", Value = 5 },
                new ChartDataPoint { Category = "Q2", Value = 8 },
            }
        };
        cut.Render(p => p.Add(c => c.Series, new[] { newSeries }));

        Assert.NotSame(seriesBefore, cut.Instance._series);
        Assert.Equal(2, cut.Instance._categories.Length);
    }

    // ─── Waterfall ────────────────────────────────────────────────────────

    [Fact]
    public void Waterfall_derives_categories_and_renders_one_rect_per_point()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleWaterfall() }));

        // Categories come straight from the points (order preserved).
        Assert.Equal(new[] { "Start", "Gain", "Loss", "End" }, cut.Instance._categories);
        // One floating bar per point; no grid/axis <line> counted here.
        Assert.Equal(4, cut.FindAll("svg.omni-chart-svg rect").Count);
    }

    [Fact]
    public void Waterfall_colors_encode_total_gain_and_loss()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleWaterfall() }));

        var rects = cut.FindAll("svg.omni-chart-svg rect");
        // Totals → neutral; positive delta → good; negative delta → danger.
        Assert.Contains("--omni-fg-soft", rects[0].GetAttribute("fill"));
        Assert.Contains("--omni-good", rects[1].GetAttribute("fill"));
        Assert.Contains("--omni-danger", rects[2].GetAttribute("fill"));
        Assert.Contains("--omni-fg-soft", rects[3].GetAttribute("fill"));
    }

    [Fact]
    public void Waterfall_rect_carries_value_tooltip()
    {
        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { SampleWaterfall() }));

        var firstTitle = cut.Find("svg.omni-chart-svg rect title");
        Assert.Contains("Start", firstTitle.TextContent);
    }

    [Fact]
    public void Waterfall_per_point_Color_overrides_semantic_default()
    {
        var custom = SampleWaterfall();
        custom.Points = new[]
        {
            new ChartDataPoint { Category = "Start", Value = 100, IsTotal = true },
            new ChartDataPoint { Category = "Gain",  Value =  40, Color = "rebeccapurple" },
            new ChartDataPoint { Category = "End",   Value = 140, IsTotal = true },
        };

        var cut = Render<OmniChart>(p => p
            .Add(c => c.Series, new[] { custom }));

        Assert.Equal("rebeccapurple", cut.FindAll("svg.omni-chart-svg rect")[1].GetAttribute("fill"));
    }

    [Fact]
    public void Stacked_column_renders_one_segment_per_series_point()
    {
        ChartSeries[] series =
        [
            new() { Title = "North", Type = ChartSeriesType.StackedColumn, Points = [new() { Category = "Q1", Value = 10 }, new() { Category = "Q2", Value = 20 }] },
            new() { Title = "South", Type = ChartSeriesType.StackedColumn, Points = [new() { Category = "Q1", Value = 5 }, new() { Category = "Q2", Value = 8 }] }
        ];

        var cut = Render<OmniChart>(parameters => parameters.Add(component => component.Series, series));

        Assert.Equal(4, cut.FindAll("svg.omni-chart-svg rect").Count);
    }

    [Fact]
    public void Bubble_uses_numeric_x_and_bounded_size_for_markers()
    {
        ChartSeries series = new()
        {
            Title = "Portfolio",
            Type = ChartSeriesType.Bubble,
            Points =
            [
                new() { Category = "A", X = 12, Value = 18, Size = 3 },
                new() { Category = "B", X = 30, Value = 9, Size = 50 }
            ]
        };

        var cut = Render<OmniChart>(parameters => parameters.Add(component => component.Series, new[] { series }));

        Assert.Equal(2, cut.FindAll("svg.omni-chart-svg circle").Count);
        Assert.All(cut.FindAll("svg.omni-chart-svg circle"), circle =>
            Assert.InRange(double.Parse(circle.GetAttribute("r")!, System.Globalization.CultureInfo.InvariantCulture), 3, 18));
    }

    [Fact]
    public void Radar_renders_a_closed_polygon_for_each_series()
    {
        ChartSeries series = new()
        {
            Title = "Quality",
            Type = ChartSeriesType.Radar,
            Points =
            [
                new() { Category = "DX", Value = 9 },
                new() { Category = "Speed", Value = 8 },
                new() { Category = "A11y", Value = 7 }
            ]
        };

        var cut = Render<OmniChart>(parameters => parameters.Add(component => component.Series, new[] { series }));

        Assert.Contains(cut.FindAll("svg.omni-chart-svg path"), path =>
            path.QuerySelector("title")?.TextContent == "Quality" && path.GetAttribute("d")!.EndsWith('Z'));
    }

    [Fact]
    public void Gauge_renders_track_value_and_configured_range()
    {
        ChartSeries series = new()
        {
            Title = "Availability",
            Type = ChartSeriesType.Gauge,
            GaugeMinimum = 0,
            GaugeMaximum = 100,
            Points = [new() { Category = "Current", Value = 82 }]
        };

        var cut = Render<OmniChart>(parameters => parameters.Add(component => component.Series, new[] { series }));

        Assert.Equal(2, cut.FindAll("svg.omni-chart-svg path").Count);
        Assert.Contains("82", cut.Find(".omni-chart-gauge-value").TextContent);
        Assert.Contains("Availability", cut.Find(".omni-chart-gauge-label").TextContent);
    }
}
