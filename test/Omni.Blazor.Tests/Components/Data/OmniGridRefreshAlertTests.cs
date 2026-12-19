namespace Omni.Blazor.Tests.Components.Data;

public sealed class OmniGridRefreshAlertTests : TestContextBase
{
    [Fact]
    public void Refresh_FalhaSeguidaDeSucesso_MantemAcaoAteConfirmarLeitura()
    {
        var reads = 0;
        var cut = Render<OmniGridRefreshAlert>(p => p
            .Add(c => c.Refresh, () => Task.FromResult(++reads == 2))
            .Add(c => c.Class, "custom")
            .Add(c => c.Style, "margin:1px")
            .AddUnmatched("data-test", "retry"));
        var alert = cut.Find("[role=alert]");
        Assert.EndsWith("custom", alert.ClassName);
        Assert.Equal("margin:1px", alert.GetAttribute("style"));
        Assert.Equal("retry", alert.GetAttribute("data-test"));

        cut.Find("button").Click();
        Assert.Equal(1, reads);
        cut.Find("button").Click();
        Assert.Equal(2, reads);
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    [Fact]
    public void Refresh_Desabilitado_NaoIniciaConsulta()
    {
        var reads = 0;
        var cut = Render<OmniGridRefreshAlert>(p => p
            .Add(c => c.Refresh, () => Task.FromResult(++reads == 1))
            .Add(c => c.Disabled, true));
        Assert.True(cut.Find("button").HasAttribute("disabled"));
        cut.Find("button").Click();
        Assert.Equal(0, reads);
    }
}
