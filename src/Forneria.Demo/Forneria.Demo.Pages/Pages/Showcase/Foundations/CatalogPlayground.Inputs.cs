using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private static readonly OmniSegmentedControl<string>.Item[] Periods =
        [new("Dia", "Dia"), new("Semana", "Semana"), new("Mês", "Mês")];
    private string _period = "Dia";
    private string? _password;
    private IEnumerable<string> _tags = [];

    private bool IsPasswordField(string key) =>
        ((_name is "OmniPassword" or "OmniSecurityCode") && key == "Value") || (_name == "OmniPasswordStrength" && key == "Password");

    private void ChangePassword(string? value) => _password = value;

    private void ChangeTags(IEnumerable<string>? values)
    {
        _tags = values?.ToArray() ?? [];
        RecordEvent($"ValueChanged · Marcadores selecionados = {_tags.Count()}");
    }

    private void ChangePeriod(string value)
    {
        _period = value;
        RecordEvent($"ValueChanged · {value}");
    }
}
