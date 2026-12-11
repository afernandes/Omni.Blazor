using System.Globalization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal sealed class PivotAccumulator(AggregateFunction aggregate = AggregateFunction.Sum)
{
    private long _count, _numericCount;
    private decimal _sum, _minimum = decimal.MaxValue, _maximum = decimal.MinValue;
    private double _floatingSum, _floatingMinimum = double.MaxValue, _floatingMaximum = double.MinValue;
    private bool _floating;
    public void Add(object? raw)
    {
        _count++;
        if (raw is null || aggregate == AggregateFunction.Count) return;
        if (raw is double or float)
        {
            double number = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
            if (!_floating)
            {
                _floating = true;
                _floatingSum = (double)_sum;
                if (_numericCount > 0) { _floatingMinimum = (double)_minimum; _floatingMaximum = (double)_maximum; }
            }
            AddFloating(number);
            return;
        }
        decimal value;
        try { value = Convert.ToDecimal(raw, CultureInfo.InvariantCulture); }
        catch (Exception error) when (error is FormatException or InvalidCastException) { return; }
        if (_floating) { AddFloating((double)value); return; }
        if (aggregate is AggregateFunction.Sum or AggregateFunction.Average) _sum += value;
        _minimum = Math.Min(_minimum, value);
        _maximum = Math.Max(_maximum, value);
        _numericCount++;
    }
    public object? Finalize(AggregateFunction fn) => fn switch
    {
        AggregateFunction.Count => _count == 0 ? null : (object)_count,
        AggregateFunction.Sum => _numericCount == 0 ? null : _floating ? (object)_floatingSum : _sum,
        AggregateFunction.Average => _numericCount == 0 ? null : _floating ? (object)(_floatingSum / _numericCount) : _sum / _numericCount,
        AggregateFunction.Min => _numericCount == 0 ? null : _floating ? (object)_floatingMinimum : _minimum,
        AggregateFunction.Max => _numericCount == 0 ? null : _floating ? (object)_floatingMaximum : _maximum,
        _ => null
    };
    private void AddFloating(double value)
    {
        if (!double.IsFinite(value)) throw new OverflowException("Pivot aggregation requires finite numeric values.");
        if (aggregate is AggregateFunction.Sum or AggregateFunction.Average)
        {
            if (!double.IsFinite(_floatingSum + value)) throw new OverflowException("Pivot aggregation exceeds the floating-point range.");
            _floatingSum += value;
        }
        _floatingMinimum = Math.Min(_floatingMinimum, value);
        _floatingMaximum = Math.Max(_floatingMaximum, value);
        _numericCount++;
    }
}
