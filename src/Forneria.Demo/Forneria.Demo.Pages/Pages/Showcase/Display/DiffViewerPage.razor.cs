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

    private readonly ExemploComparacaoTexto[] _exemplos =
    [
        new("Pedido", "Acompanhe a mudança de status e a inclusão de uma observação.",
            "Pedido 2048\nStatus: recebido\nEntrega: balcão",
            "Pedido 2048\nStatus: em preparo\nEntrega: balcão\nObservação: sem cebola",
            DiffGranularity.Word),
        new("Horário e SKU", "Compare os dígitos do horário de entrega e do identificador de estoque.",
            "Entrega: 19:30\nSKU-1843", "Entrega: 19:40\nSKU-1848", DiffGranularity.Character),
        new("Código", "Uma instrução foi inserida entre duas chamadas modificadas. Observe os números de linha em cada versão.",
            "var taxa = CalcularTaxa(pedido);\nreturn EmitirResumo(pedido);",
            "var taxa = CalcularTaxa(venda);\nRegistrarAuditoria();\nreturn EmitirResumo(venda);",
            DiffGranularity.Word, ladoALado: true)
    ];
}
