using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class FormEvolutionTests
{
    [Fact]
    public void Calculate_ExtendedSchema_PreservesOrderAndBankersRounding()
    {
        var values = new decimal[] { 3.125m, 1m, 0m, 0m };
        var schema = DataFormSchema<decimal[]>.Create(f => f.AutoGenerateFields(false)
            .Calculate(m => m[2] = decimal.Round(m[0] * m[1], 2, MidpointRounding.ToEven)));
        var extended = schema.Extend(f => f.Calculate(m => m[3] = m[2] + 1m));
        extended.Recalculate(values);
        Assert.Equal(4.12m, values[3]);
        values[1] = 2m;
        extended.Recalculate(values);
        Assert.Equal(7.25m, values[3]);
    }
}
