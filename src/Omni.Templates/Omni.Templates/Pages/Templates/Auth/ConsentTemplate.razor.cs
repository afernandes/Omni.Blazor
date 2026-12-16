using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Auth;

public partial class ConsentTemplate
{
    private string? _message;
    private void Simulate(bool allowed)
    {
        var decision = allowed ? "autorizado" : "negado";
        _message = $"Acesso {decision} na simulação. Nenhuma permissão real foi alterada.";
    }

    private record Scope(string Icon, string Title, string Desc);
    private readonly List<Scope> _scopes = new()
    {
        new("user", "Perfil e e-mail", "Ver seu nome, foto e endereço de e-mail."),
        new("package", "Ler seus pedidos", "Acessar o histórico de pedidos da sua conta."),
        new("settings", "Gerenciar cardápio", "Criar e editar itens do cardápio em seu nome."),
    };
}
