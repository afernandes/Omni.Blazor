using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Display;

public partial class DiffViewerPage
{
    private static readonly OmniSegmentedControl<DiffGranularity>.Item[] Modos =
    [
        new(DiffGranularity.Line, "Linha"),
        new(DiffGranularity.Word, "Palavra"),
        new(DiffGranularity.Character, "Caractere")
    ];

    private static readonly OmniSegmentedControl<DiffWhitespaceMode>.Item[] ModosDeEspaco =
    [
        new(DiffWhitespaceMode.Exact, "Exatos"),
        new(DiffWhitespaceMode.TrimEdges, "Ignorar nas pontas"),
        new(DiffWhitespaceMode.NormalizeRuns, "Normalizar sequências")
    ];

    private readonly ExemploComparacaoTexto[] _exemplos =
    [
        new("Pedido", "Revise a mudança de status e a observação adicionada. Expanda os dados do pedido ou alterne as opções para revelar diferenças de caixa e espaçamento.",
            "Pedido 2048\nLoja: Centro\nCanal: aplicativo\nCliente: Ana Lima\nPagamento: Pix\nStatus: recebido\nEntrega: balcão",
            "PEDIDO 2048\n  Loja: Centro\nCanal: aplicativo\nCliente: Ana   Lima\nPagamento: Pix\nStatus: em preparo\nEntrega: balcão\nObservação: sem cebola",
            DiffGranularity.Word, revisaoPedido: true),
        new("Parágrafo reformatado", "O aviso passou de duas para quatro linhas. Compare as versões: apenas a palavra “terça” mudou para “quinta”.",
            "A retirada do pedido está prevista para terça pela manhã.\nApresente o comprovante no balcão.",
            "A retirada do pedido\nestá prevista para quinta\npela manhã. Apresente o\ncomprovante no balcão.",
            DiffGranularity.Word, ladoALado: true, paragrafo: true),
        new("Horário e SKU", "Compare os dígitos do horário de entrega e do identificador de estoque.",
            "Entrega: 19:30\nSKU-1843", "Entrega: 19:40\nSKU-1848", DiffGranularity.Character),
        new("Código", "Uma instrução foi inserida entre duas chamadas modificadas. Observe os números de linha em cada versão.",
            "var taxa = CalcularTaxa(pedido);\nreturn EmitirResumo(pedido);",
            "var taxa = CalcularTaxa(venda);\nRegistrarAuditoria();\nreturn EmitirResumo(venda);",
            DiffGranularity.Word, ladoALado: true)
    ];
}
