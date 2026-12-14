using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class DocumentViewerExample
{
    private static readonly DocumentSource Instructions =
        new("Retirada", DocumentKind.Text, Text: "Apresente o número do pedido no balcão.");
}
