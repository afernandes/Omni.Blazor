using System.Diagnostics.CodeAnalysis;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

internal sealed record Screen(string Id, string Title,
    [property: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type Component)
{
    public static readonly Screen[] All =
    [
        new("account", "Acesso e perfil", typeof(AccountScreen)),
        new("users", "Administração de usuários", typeof(UsersScreen)),
        new("metrics", "Indicadores de pedidos", typeof(MetricsScreen)),
        new("sales", "Estoque, vendas e CRM", typeof(SalesScreen)),
        new("planner", "Agenda de tarefas", typeof(PlannerScreen)),
    ];

    public static Screen? Find(string? id) => Array.Find(All, screen => screen.Id == id);
}
