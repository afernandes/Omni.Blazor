using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class DiagramCanvasExample
{
    private static readonly DiagramSchema Flow = DiagramSchema.Create(diagram => diagram
        .Node("order", node => node.Text("Pedido recebido", "Entrada").Input(false)
            .Output("Enviar", DiagramPortKind.Success))
        .Node("delivery", node => node.Text("Entrega", "Saída"))
        .Connect("route", "order", "Enviar", "delivery")
        .AutoLayout());
}
