using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class KanbanExample
{
    private readonly KanbanColumn[] BoardColumns =
        [new() { Id = "todo", Title = "A fazer" }, new() { Id = "done", Title = "Concluído" }];
    private readonly string[] Cards = ["Conferir estoque", "Revisar pedido", "Emitir nota"];
    private readonly Dictionary<string, string> _stages = new();

    private string Stage(string card) => _stages.GetValueOrDefault(card, card == "Emitir nota" ? "done" : "todo");

    private void MoveCard(string card, string stage) => _stages[card] = stage;
}
