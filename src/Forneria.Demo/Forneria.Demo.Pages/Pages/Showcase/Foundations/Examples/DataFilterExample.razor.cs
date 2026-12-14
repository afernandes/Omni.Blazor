using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class DataFilterExample
{
    private static readonly DataFilterSchema<PlaygroundOrder> OrderFilter =
        DataFilterSchema<PlaygroundOrder>.Create(schema =>
        {
            schema.Field(order => order.City, field => field.Id("city").Title("Cidade"));
            schema.Field(order => order.Units, field => field.Id("units").Title("Quantidade"));
        });

    private static readonly PlaygroundOrder[] Orders = [new("Recife", "Loja", 12), new("Manaus", "Site", 6)];
}
