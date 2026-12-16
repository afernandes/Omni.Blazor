using Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class PrebuiltCatalog
{
    [Inject] private ThemeService Theme { get; set; } = default!;

    private static readonly CatalogItem[] Templates =
    [
        new("Perfil / Conta", "Conta", "ProfileTemplate.razor"),
        new("Logs de auditoria", "Administração", "AuditLogTemplate.razor"),
        new("Árvore de permissões", "Administração", "PermissionsTemplate.razor"),
        new("Papéis (Roles)", "Administração", "RolesTemplate.razor"),
        new("Sessões ativas (admin)", "Administração", "SessionsTemplate.razor"),
        new("Configurações", "Administração", "SettingsTemplate.razor"),
        new("Tabela de usuários (admin)", "Administração", "UsersTemplate.razor"),
        new("Consentimento OAuth", "Autenticação", "ConsentTemplate.razor"),
        new("Confirmação de e-mail", "Autenticação", "EmailConfirmTemplate.razor"),
        new("Recuperar senha", "Autenticação", "ForgotPasswordTemplate.razor"),
        new("Conta bloqueada (lockout)", "Autenticação", "LockoutTemplate.razor"),
        new("Login", "Autenticação", "LoginTemplate.razor"),
        new("Cadastro", "Autenticação", "RegisterTemplate.razor"),
        new("Redefinir senha", "Autenticação", "ResetPasswordTemplate.razor"),
        new("Sessão expirada", "Autenticação", "SessionExpiredTemplate.razor"),
        new("Verificação em duas etapas (2FA)", "Autenticação", "TwoFactorTemplate.razor"),
        new("Dashboard", "Indicadores", "DashboardTemplate.razor"),
        new("Erro 403 — Acesso negado", "Erros", "ForbiddenTemplate.razor"),
        new("Manutenção", "Erros", "MaintenanceTemplate.razor"),
        new("Erro 404 — Não encontrado", "Erros", "NotFoundTemplate.razor"),
        new("Erro 500 — Erro interno", "Erros", "ServerErrorTemplate.razor"),
        new("Planos (seleção)", "Marketing", "PricingTemplate.razor"),
        new("Banners & avisos", "Outros", "BannersTemplate.razor"),
        new("Estado vazio", "Outros", "EmptyTemplate.razor"),
        new("Layout completo", "Estrutura", "AppShellFullTemplate.razor"),
        new("App shell (topbar + sidebar)", "Estrutura", "AppShellTemplate.razor"),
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

    private static readonly string[] CategoryOptions = Templates.Select(item => item.Category).Distinct().Prepend(string.Empty).ToArray();
}
