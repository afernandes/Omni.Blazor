using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniPivotGrid<TItem>
{
    /// <summary>Enables detail actions for nonempty cells. Local results include the matching source records.
    /// Remote results provide row, column and parent identifiers for the consumer's detail query.</summary>
    [Parameter] public EventCallback<PivotDrillThrough<TItem>> DrillThrough { get; set; }

    private (int Row, int Column, TItem Item)[] _sources = [];
    private int _remoteMeasure;
    private int _remoteChartPage;

    private Task OpenDetailsAsync(int row, int column, string measure, object? value)
    {
        var records = _sources.Where(source => source.Row == row && source.Column == column)
            .Select(source => source.Item).ToArray();
        var label = _cols.Count == 0 ? Texts.Total : string.Join(" / ",
            PathTo(_visibleColLeaves[column]).Select(node => node.Field.KeyText(node.Key)));
        return DrillThrough.InvokeAsync(new(_bodyRows[row].ChartCategory, label, measure, value, Array.AsReadOnly(records))
        { Configuration = CurrentConfiguration() });
    }

    private Task OpenRemoteDetailsAsync(PivotAggregateRow row, PivotAggregateColumn column, decimal value)
    {
        return DrillThrough.InvokeAsync(new(row.Label, column.Title, column.Title, value, [], row.Id, column.Id, _aggregateParent)
        { Configuration = CurrentConfiguration() });
    }

    private static ChartSeries RemoteSeries(PivotAggregatePage page, int column, int offset) => new()
    {
        Title = page.Columns[column].Title,
        Type = ChartSeriesType.Column,
        Points = page.Rows.Skip(offset).Take(ChartPageSize).Where(row => row.Values[column].HasValue)
            .Select(row => new ChartDataPoint { Category = row.Label, Value = (double)row.Values[column]!.Value }).ToArray()
    };
}
