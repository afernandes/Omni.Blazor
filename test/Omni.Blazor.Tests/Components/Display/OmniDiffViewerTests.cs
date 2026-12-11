using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Display;

public sealed class OmniDiffViewerTests : TestContextBase
{
    [Fact]
    public void Render_PalavrasNoModoUnificado_MostraContextoUmaVez()
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, "Status: recebido.")
            .Add(x => x.After, "Status: em preparo.").Add(x => x.Granularity, DiffGranularity.Word));
        var code = view.Find("code");
        Assert.Equal("Status: recebidoem preparo.", code.TextContent);
        Assert.Equal("recebido", view.Find("del").TextContent);
        Assert.Equal("em preparo", view.Find("ins").TextContent);
    }

    [Theory]
    [InlineData("SKU-1843", "SKU-1848", "3", "8")]
    [InlineData("Entrega: 19:30", "Entrega: 19:40", "3", "4")]
    [InlineData("Equipe: 👩🏽‍💻", "Equipe: 👨🏼‍💻", "👩🏽‍💻", "👨🏼‍💻")]
    [InlineData("Texto: e\u0301", "Texto: e\u0302", "e\u0301", "e\u0302")]
    public void Render_CaractereCompostoOuDigito_DestacaGrafemaInteiro(string antes, string depois, string removido, string adicionado)
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, antes).Add(x => x.After, depois)
            .Add(x => x.Granularity, DiffGranularity.Character).Add(x => x.SideBySide, true));
        Assert.Equal(removido, view.Find("del").TextContent);
        Assert.Equal(adicionado, view.Find("ins").TextContent);
        Assert.Equal(new[] { antes, depois }, view.FindAll("code").Select(x => x.TextContent));
    }

    [Theory]
    [InlineData(DiffGranularity.Line)]
    [InlineData(DiffGranularity.Word)]
    [InlineData(DiffGranularity.Character)]
    public void Render_InsercaoEntreModificacoes_AlinhaNumerosDasDuasVersoes(DiffGranularity modo)
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, "var taxa = Calcular(pedido);\nreturn Emitir(pedido);")
            .Add(x => x.After, "var taxa = Calcular(venda);\nRegistrarAuditoria();\nreturn Emitir(venda);")
            .Add(x => x.SideBySide, true).Add(x => x.Granularity, modo));
        var rows = view.FindAll("tbody tr");
        Assert.Equal(new[] { "1", "", "2" }, rows.Select(x => x.Children[0].TextContent));
        Assert.Equal(new[] { "1", "2", "3" }, rows.Select(x => x.Children[1].TextContent));
        Assert.Contains("omni-diff-added", rows[1].ClassName);
        Assert.Equal(2, view.FindAll(".omni-diff-modified").Count);
    }

    [Fact]
    public void Render_MudancasSeparadasComMarkupEPontuacao_PreservaTrechosComunsComoTexto()
    {
        const string antes = "<a> SKU: 1843, lote: 2026.";
        const string depois = "<a> SKU: 1848, lote: 2027.";
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, antes).Add(x => x.After, depois)
            .Add(x => x.Granularity, DiffGranularity.Character).Add(x => x.SideBySide, true));
        Assert.Equal(new[] { "3", "6" }, view.FindAll("del").Select(x => x.TextContent));
        Assert.Equal(new[] { "8", "7" }, view.FindAll("ins").Select(x => x.TextContent));
        Assert.Empty(view.FindAll("code a"));
        Assert.Equal(new[] { antes, depois }, view.FindAll("code").Select(x => x.TextContent));
    }

    [Fact]
    public void Render_OrcamentoInsuficienteParaDetalhar_PreservaComparacaoPorLinha()
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, "Entrega: 19:30").Add(x => x.After, "Entrega: 19:40")
            .Add(x => x.Granularity, DiffGranularity.Character).Add(x => x.MaxComparisonCells, 4));
        Assert.Empty(view.FindAll("[role=alert]"));
        Assert.Equal(new[] { "Entrega: 19:30", "Entrega: 19:40" }, view.FindAll("code").Select(x => x.TextContent));
    }

    [Fact]
    public void Render_ConteudoHtml_ExibeCodigoSemExecutarMarkup()
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, "antes").Add(x => x.After, "<script>alert(1)</script>")
            .Add(x => x.Class, "custom").Add(x => x.Style, "margin:1px").AddUnmatched("data-test", "diff"));
        Assert.Empty(view.FindAll("script"));
        Assert.Contains("<script>alert(1)</script>", view.Find(".omni-diff-added code").TextContent);
        Assert.EndsWith("custom", view.Find(".omni-diff-viewer").ClassName);
    }

    [Fact]
    public void Compare_LinhaInserida_NaoDeslocaTodasAsLinhasSeguintes()
    {
        var lines = TextDiff.Compare("a\nb\nc", "a\nx\nb\nc", 100, 100);
        Assert.Single(lines, x => x.Kind == TextDiffKind.Added);
        Assert.Equal(3, lines.Count(x => x.Kind == TextDiffKind.Unchanged));
    }

    [Fact]
    public void Render_MatrizAcimaDoLimite_ExibeLimiteSemAlocarMatriz()
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, "a\nb").Add(x => x.After, "c\nd").Add(x => x.MaxComparisonCells, 4));
        Assert.NotNull(view.Find("[role=alert]"));
        Assert.Empty(view.FindAll("table"));
    }
}
