using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class DateRangePickerExample
{
    private DateOnly? _from;
    private DateOnly? _to;
    private void FromChanged(DateOnly? value) => _from = value;
    private void ToChanged(DateOnly? value) => _to = value;
}
