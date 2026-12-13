using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private readonly KanbanColumn[] BoardColumns =
        [new() { Id = "todo", Title = "A fazer" }, new() { Id = "done", Title = "Concluído" }];
    private readonly string[] Cards = ["Conferir estoque", "Revisar pedido", "Emitir nota"];
    private readonly Dictionary<string, string> _stages = new();

    private string Stage(string card) => _stages.GetValueOrDefault(card, card == "Emitir nota" ? "done" : "todo");

    private void MoveCard(string card, string stage)
    {
        _stages[card] = stage;
        RecordEvent($"ColumnSetter · {card} · {stage}");
    }

    private void CardSelected(string card) => RecordEvent($"CardClick · {card}");
    private void TaskSelected(string task) => RecordEvent($"TaskClick · {task}");

    private static readonly DateTime ProjectStart = new(2026, 9, 14);
    private static readonly string[] Activities = ["Planejamento", "Execução", "Entrega"];
    private static readonly GanttSchema<string> Plan = GanttSchema<string>.Create(gantt =>
        gantt.Task(task => task, task => ProjectStart.AddDays(Array.IndexOf(Activities, task) * 3),
            task => ProjectStart.AddDays(Array.IndexOf(Activities, task) * 3 + 2)));

    private static readonly string[] Products =
        Enumerable.Range(1, 1000).Select(index => $"Produto {index:0000}").ToArray();
}
