using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Display;

internal sealed class ExemploComparacaoTexto(string titulo, string descricao, string antes, string depois,
    DiffGranularity granularidade, bool ladoALado = false, bool revisaoPedido = false, bool paragrafo = false)
{
    internal bool IgnorarQuebras { get; set; } = paragrafo;
    internal int Contexto { get; set; } = revisaoPedido ? 1 : 3;
    internal int MaxCaracteres { get; set; } = 100_000;
    internal int MaxCelulas { get; set; } = 1_000_000;
    internal string? Rotulo { get; set; } = $"Diferenças · {titulo}";
    internal string? TituloAcessivel => string.IsNullOrWhiteSpace(Rotulo) ? null : Rotulo;
    internal DiffWhitespaceMode Espacos { get; set; } = revisaoPedido ? DiffWhitespaceMode.NormalizeRuns : DiffWhitespaceMode.Exact;
    internal bool IgnorarCaixa { get; set; } = revisaoPedido;
    internal bool ParearLinhas { get; set; } = true;
    internal bool Recolher { get; set; } = revisaoPedido;

    internal string Codigo => $"""
        <OmniDiffViewer Before="@antes" After="@depois"
                        Granularity="DiffGranularity.{Granularidade}" SideBySide="{Valor(LadoALado)}"
                        Whitespace="DiffWhitespaceMode.{Espacos}" IgnoreCase="{Valor(IgnorarCaixa)}"
                        IgnoreLineBreaks="{Valor(IgnorarQuebras)}" DetectSimilarLines="{Valor(ParearLinhas)}"
                        CollapseUnchanged="{Valor(Recolher)}" ContextLines="{Contexto}"
                        MaxCharacters="{MaxCaracteres}" MaxComparisonCells="{MaxCelulas}"{AtributoRotulo} />
        """;

    private string AtributoRotulo => TituloAcessivel is { } tituloAcessivel
        ? $" AriaLabel=\"{System.Net.WebUtility.HtmlEncode(tituloAcessivel).Replace("@", "@@")}\""
        : "";

    private static string Valor(bool valor) => valor ? "true" : "false";

    internal string Titulo { get; } = titulo;
    internal string Descricao { get; } = descricao;
    internal string Antes { get; set; } = antes;
    internal string Depois { get; set; } = depois;
    internal DiffGranularity Granularidade { get; set; } = granularidade;
    internal bool LadoALado { get; set; } = ladoALado;
}
