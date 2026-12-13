namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class TimePickerExample
{
    private TimeOnly _time = new(9, 30);
    private void ChangeTime(TimeOnly time) => _time = time;
}
