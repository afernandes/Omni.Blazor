using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class GanttExample
{
    private static readonly DateTime ProjectStart = new(2026, 9, 14);
    private static readonly string[] Activities = ["Planejamento", "Execução", "Entrega"];
    private static readonly GanttSchema<string> Plan = GanttSchema<string>.Create(gantt =>
        gantt.Task(task => task, task => ProjectStart.AddDays(Array.IndexOf(Activities, task) * 3),
            task => ProjectStart.AddDays(Array.IndexOf(Activities, task) * 3 + 2)));
}
