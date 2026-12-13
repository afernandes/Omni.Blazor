using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class DatePickerExample
{
    private DateTime? _date;
    private void DateChanged(DateTime? value) => _date = value;
}
