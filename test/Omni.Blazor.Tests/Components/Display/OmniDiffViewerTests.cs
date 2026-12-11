using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Display;

public sealed class OmniDiffViewerTests : TestContextBase
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Render_ParagrafoRedistribuido_DestacaSomentePalavraEditada(bool separado)
    {
        const string antes = "Retirada na terça de manhã.\nApresente o comprovante.";
        const string depois = "Retirada na\nquinta de manhã. Apresente\no comprovante.";
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, antes).Add(x => x.After, depois)
            .Add(x => x.IgnoreLineBreaks, true).Add(x => x.SideBySide, separado));
        Assert.Equal("terça", view.Find("del").TextContent);
        Assert.Equal("quinta", view.Find("ins").TextContent);
        if (separado)
            Assert.Equal(new[] { antes, depois }, view.FindAll("code").Select(x => x.TextContent));
        else
            Assert.Equal(depois.Replace("quinta", "terçaquinta"), view.Find("code").TextContent);
    }

    [Theory]
    [InlineData(DiffGranularity.Word)]
    [InlineData(DiffGranularity.Character)]
    public void Render_ApenasQuebrasEIndentacao_PreservaConteudoSemMarcas(DiffGranularity detail)
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, "um dois 👩🏽‍💻")
            .Add(x => x.After, "um\r\n  dois\r👩🏽‍💻\n").Add(x => x.IgnoreLineBreaks, true)
            .Add(x => x.Granularity, detail).Add(x => x.SideBySide, true));
        Assert.Empty(view.FindAll("ins,del"));
        Assert.Equal("um dois 👩🏽‍💻", view.Find("code").TextContent);
    }

    [Fact]
    public void Render_TextoContinuoAcimaDoOrcamento_ExibeLimite()
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, "um dois").Add(x => x.After, "três quatro")
            .Add(x => x.IgnoreLineBreaks, true).Add(x => x.MaxComparisonCells, 3));
        Assert.NotNull(view.Find("[role=alert]"));
    }

    [Theory]
    [InlineData(DiffGranularity.Word)]
    [InlineData(DiffGranularity.Character)]
    public void Render_RevisaoNormalizada_PreservaOriginaisEDestacaSomenteMudanca(DiffGranularity detail)
    {
        const string before = "  PEDIDO   SKU-1  ";
        const string after = "pedido\tSKU-2";
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, before).Add(x => x.After, after)
            .Add(x => x.Whitespace, DiffWhitespaceMode.NormalizeRuns).Add(x => x.IgnoreCase, true)
            .Add(x => x.Granularity, detail).Add(x => x.SideBySide, true));
        Assert.Equal(new[] { before, after }, view.FindAll("code").Select(x => x.TextContent));
        Assert.Equal("1", view.Find("del").TextContent);
        Assert.Equal("2", view.Find("ins").TextContent);
    }

    [Theory]
    [InlineData(DiffWhitespaceMode.Exact, 0)]
    [InlineData(DiffWhitespaceMode.TrimEdges, 1)]
    [InlineData(DiffWhitespaceMode.NormalizeRuns, 2)]
    public void Render_EspacosECaixa_RespeitaModoPorLinha(DiffWhitespaceMode mode, int equivalent)
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, " A  \nB  C").Add(x => x.After, "a\nb c")
            .Add(x => x.Whitespace, mode).Add(x => x.IgnoreCase, true).Add(x => x.SideBySide, true)
            .Add(x => x.DetectSimilarLines, false));
        Assert.Equal(equivalent, view.FindAll("tbody tr").Count(row => row.Children[0].TextContent != ""
            && row.Children[1].TextContent != ""));
        Assert.Empty(view.FindAll(".omni-diff-modified"));
        Assert.Contains(" A  ", view.FindAll("code").Select(x => x.TextContent));
    }

    [Fact]
    public void Render_PareamentoDesativado_MostraRemocaoEInclusaoSeparadas()
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, "Pedido 123").Add(x => x.After, "Pedido 124")
            .Add(x => x.Granularity, DiffGranularity.Word).Add(x => x.DetectSimilarLines, false));
        Assert.Single(view.FindAll(".omni-diff-removed"));
        Assert.Single(view.FindAll(".omni-diff-added"));
    }

    [Fact]
    public void Render_RegioesSemAlteracao_ExpandeERecolheIndependentemente()
    {
        var view = Render<OmniDiffViewer>(p => p.Add(x => x.Before, "a\nb\nc\nX\nd\ne\nf")
            .Add(x => x.After, "a\nb\nc\nY\nd\ne\nf").Add(x => x.CollapseUnchanged, true)
            .Add(x => x.ContextLines, 1));
        Assert.Equal(new[] { "c", "X", "Y", "d" }, view.FindAll("code").Select(x => x.TextContent));
        view.Find("button").Click();
        Assert.Equal(new[] { "true", "false" }, view.FindAll("button").Select(x => x.GetAttribute("aria-expanded")));
        Assert.Equal(new[] { "a", "b", "c", "X", "Y", "d" }, view.FindAll("code").Select(x => x.TextContent));
        view.Find("button").Click();
        Assert.Equal(4, view.FindAll("code").Count);
    }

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
