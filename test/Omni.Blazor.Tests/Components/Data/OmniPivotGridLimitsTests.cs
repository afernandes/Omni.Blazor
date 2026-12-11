using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class OmniPivotGridLimitsTests : TestContextBase
{
    private static RenderFragment Rows => builder =>
    {
        builder.OpenComponent<OmniPivotRow<VendaPivot>>(0);
        builder.AddAttribute(1, "Value", (Func<VendaPivot, object?>)(item => item.Categoria));
        builder.CloseComponent();
    };
    private static RenderFragment Columns => builder =>
    {
        builder.OpenComponent<OmniPivotColumn<VendaPivot>>(0);
        builder.AddAttribute(1, "Value", (Func<VendaPivot, object?>)(item => item.Ano));
        builder.CloseComponent();
    };
    private static RenderFragment Values => builder =>
    {
        builder.OpenComponent<OmniPivotValue<VendaPivot>>(0);
        builder.AddAttribute(1, "Value", (Func<VendaPivot, object?>)(item => item.Valor));
        builder.AddAttribute(2, "FormatString", "{0:0}");
        builder.CloseComponent();
    };

    [Fact]
    public void Render_RegistrosStruct_AgregaCelulasSemPerderIdentidade()
    {
        var view = Render<OmniPivotGrid<VendaPivot>>(p => p.Add(x => x.Data, [new("A", 2026, 12m), new("A", 2026, 3m)])
            .Add(x => x.Rows, Rows).Add(x => x.Columns, Columns).Add(x => x.Values, Values));
        view.WaitForAssertion(() => Assert.Equal("15", view.Find("tbody .omni-pivot-value").TextContent.Trim()));
    }

    [Fact]
    public void Render_MatrizOuEntradaExcedeLimite_InterrompeMaterializacao()
    {
        var view = Render<OmniPivotGrid<VendaPivot>>(p => p.Add(x => x.Data, [new("A", 2025, 12m), new("A", 2026, 3m)])
            .Add(x => x.Rows, Rows).Add(x => x.Columns, Columns).Add(x => x.Values, Values).Add(x => x.MaxCells, 1));
        view.WaitForAssertion(() => Assert.True(view.Instance.LimitExceeded));
        Assert.Empty(view.FindAll("table"));
        Assert.Single(view.FindAll("[role=alert]"));
        view.Render(p => p.Add(x => x.MaxCells, 100).Add(x => x.MaxDataItems, 1));
        Assert.True(view.Instance.LimitExceeded);
    }
}
