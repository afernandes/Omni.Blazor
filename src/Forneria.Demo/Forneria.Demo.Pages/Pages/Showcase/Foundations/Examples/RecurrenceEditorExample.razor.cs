using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class RecurrenceEditorExample
{
    private RecurrenceRule _rule = new(new(2027, 1, 1), new(9, 0), RecurrenceFrequency.Daily,
        TimeZoneId: "America/Sao_Paulo");
}
