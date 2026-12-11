using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class PivotAccumulatorTests
{
    [Fact]
    public void Add_MinimoOuContagem_NaoCalculaSomaDesnecessaria()
    {
        var minimum = new PivotAccumulator(AggregateFunction.Min);
        minimum.Add(decimal.MaxValue);
        minimum.Add(decimal.MaxValue);
        Assert.Equal(decimal.MaxValue, minimum.Finalize(AggregateFunction.Min));
        var count = new PivotAccumulator(AggregateFunction.Count);
        count.Add(double.NaN);
        count.Add(null);
        Assert.Equal(2L, count.Finalize(AggregateFunction.Count));
    }

    [Fact]
    public void Add_DecimaisMonetarios_PreservaPrecisao()
    {
        var accumulator = new PivotAccumulator();
        accumulator.Add(10000000000000000.01m);
        accumulator.Add(0.02m);
        Assert.Equal(10000000000000000.03m, Assert.IsType<decimal>(accumulator.Finalize(AggregateFunction.Sum)));
    }

    [Fact]
    public void Add_FloatingEInteiros_PreservaFaixaDoTipoDeEntrada()
    {
        var accumulator = new PivotAccumulator();
        accumulator.Add(1);
        accumulator.Add(1e100);
        Assert.Equal(1e100, Assert.IsType<double>(accumulator.Finalize(AggregateFunction.Sum)));
        Assert.Equal(1d, accumulator.Finalize(AggregateFunction.Min));
    }

    [Fact]
    public void Add_OverflowOuNaoFinito_RejeitaResultadoInvalido()
    {
        var accumulator = new PivotAccumulator();
        accumulator.Add(decimal.MaxValue);
        Assert.Throws<OverflowException>(() => accumulator.Add(1m));
        Assert.Throws<OverflowException>(() => new PivotAccumulator().Add(double.NaN));
    }
}
