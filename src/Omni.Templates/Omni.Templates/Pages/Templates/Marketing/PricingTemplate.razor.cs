using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Marketing;

public partial class PricingTemplate
{
    private string? _message;
    private void Simulate() => _message = $"Plano selecionado na demonstração: {_sel?.Name}";

    private record Plan(string Name, string Desc, string Price, string? Badge);
    private readonly List<Plan> _plans = new()
    {
        new("Trial", "Todos os recursos por 14 dias.", "R$ 0", null),
        new("Pro", "Para um negócio em crescimento.", "R$ 99", "POPULAR"),
        new("Scale", "Múltiplas lojas e relatórios avançados.", "R$ 249", null),
    };
    private Plan? _sel;
    protected override void OnInitialized() => _sel = _plans[1];
}
