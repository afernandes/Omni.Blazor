using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class SchedulerExample
{
    private static readonly SchedulerSchema<PlaygroundMeeting> Agenda =
        SchedulerSchema<PlaygroundMeeting>.Create(builder => builder
            .Range(item => item.Start, item => item.End).Text(item => item.Title).Height("420px"));
    private static readonly DateTime FirstDay = new(2026, 9, 14);
    private static readonly PlaygroundMeeting[] Meetings =
        [new(FirstDay.AddHours(9), FirstDay.AddHours(10), "Planejamento")];
    private DateTime _day = FirstDay;
    private void DayChanged(DateTime value) => _day = value;
}
