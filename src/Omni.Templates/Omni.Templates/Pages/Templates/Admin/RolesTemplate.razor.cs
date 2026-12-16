using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Admin;

public partial class RolesTemplate
{
    private record RoleRow(string Name, string Desc, bool Default, bool Public, int Perms, int Users, string[] Members);

    private readonly List<RoleRow> _roles = new()
    {
        new("Administrador", "Acesso total ao sistema.", true, false, 32, 3, new[]{"MT","DA","BS"}),
        new("Gerente", "Gestão de operação e relatórios.", false, false, 24, 5, new[]{"DA","BS","RL"}),
        new("Operador", "Operação do PDV e pedidos.", false, true, 12, 14, new[]{"CM","LP","AR"}),
        new("Financeiro", "Caixa, faturas e conciliação.", false, false, 9, 2, new[]{"PG","MT"}),
        new("Somente leitura", "Visualização de dashboards.", false, true, 4, 8, new[]{"AR","LP"}),
    };
}
