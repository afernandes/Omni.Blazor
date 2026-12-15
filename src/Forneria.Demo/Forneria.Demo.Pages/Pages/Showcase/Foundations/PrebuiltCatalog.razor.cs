using Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class PrebuiltCatalog
{
    [Inject] private ThemeService Theme { get; set; } = default!;

    private static readonly CatalogItem[] Templates =
    [
        new("Perfil / Conta", "Account", "ProfileTemplate.razor"),
        new("Logs de auditoria", "Admin", "AuditLogTemplate.razor"),
        new("Árvore de permissões", "Admin", "PermissionsTemplate.razor"),
        new("Papéis (Roles)", "Admin", "RolesTemplate.razor"),
        new("Sessões ativas (admin)", "Admin", "SessionsTemplate.razor"),
        new("Configurações", "Admin", "SettingsTemplate.razor"),
        new("Tabela de usuários (admin)", "Admin", "UsersTemplate.razor"),
        new("Consentimento OAuth", "Auth", "ConsentTemplate.razor"),
        new("Confirmação de e-mail", "Auth", "EmailConfirmTemplate.razor"),
        new("Recuperar senha", "Auth", "ForgotPasswordTemplate.razor"),
        new("Conta bloqueada (lockout)", "Auth", "LockoutTemplate.razor"),
        new("Login", "Auth", "LoginTemplate.razor"),
        new("Cadastro", "Auth", "RegisterTemplate.razor"),
        new("Redefinir senha", "Auth", "ResetPasswordTemplate.razor"),
        new("Sessão expirada", "Auth", "SessionExpiredTemplate.razor"),
        new("Verificação em duas etapas (2FA)", "Auth", "TwoFactorTemplate.razor"),
        new("Dashboard", "Dashboard", "DashboardTemplate.razor"),
        new("Erro 403 — Acesso negado", "Error", "ForbiddenTemplate.razor"),
        new("Manutenção", "Error", "MaintenanceTemplate.razor"),
        new("Erro 404 — Não encontrado", "Error", "NotFoundTemplate.razor"),
        new("Erro 500 — Erro interno", "Error", "ServerErrorTemplate.razor"),
        new("Planos (seleção)", "Marketing", "PricingTemplate.razor"),
        new("Banners & avisos", "Misc", "BannersTemplate.razor"),
        new("Estado vazio", "Misc", "EmptyTemplate.razor"),
        new("Layout completo", "Shell", "AppShellFullTemplate.razor"),
        new("App shell (topbar + sidebar)", "Shell", "AppShellTemplate.razor"),
    ];

    private string _search = "";
    private string _category = "";
    private CatalogItem? _selected;
    private string _source = "";

    protected override Task OnAfterRenderAsync(bool firstRender) =>
        firstRender ? Theme.InitializeAsync() : Task.CompletedTask;

    private bool Matches(string title, string category) =>
        (_category.Length == 0 || category == _category)
        && title.Contains(_search.Trim(), StringComparison.OrdinalIgnoreCase);

    private void Show(CatalogItem item)
    {
        _selected = item;
        _source = item.ReadSource();
    }
}
