namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class CalendarExample
{
    private static readonly DateOnly SampleDate = new(2026, 9, 14);
    private DateOnly? _selectedDay = SampleDate;
    private void SelectDay(DateOnly day) => _selectedDay = day;
}
