using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class ThemePreview
{
    [SupplyParameterFromQuery] private string? Theme { get; set; }
    [SupplyParameterFromQuery] private string? Mode { get; set; }
    [Inject] private DialogService Dialog { get; set; } = default!;

    private readonly string[] _orders = ["Vera", "Ana", "Luís"];
    private ThemeDefinition _theme = ThemeDefinition.Default;
    private int _count;
    private string _name = "";
    private string _result = "";
    private bool _error;

    protected override void OnParametersSet() =>
        _theme = ThemeDefinition.TryParse(Theme, out var parsed) ? parsed : ThemeDefinition.Default;

    private void Add()
    {
        _count++;
        _result = $"{_count} item(ns) na simulação.";
    }

    private async Task CheckoutAsync()
    {
        _error = string.IsNullOrWhiteSpace(_name);
        if (_error) return;
        if (_count == 0)
        {
            _result = "Adicione um item.";
            return;
        }

        if (await Dialog.Confirm($"Confirmar {_count} item(ns)?", "Revisar pedido") == true)
        {
            _count = 0;
            _result = "Simulação concluída.";
        }
    }

    private IReadOnlyDictionary<string, object> FeedbackAttributes => new Dictionary<string, object>
    {
        ["aria-invalid"] = _error ? "true" : "false",
        ["aria-describedby"] = "feedback"
    };
}
