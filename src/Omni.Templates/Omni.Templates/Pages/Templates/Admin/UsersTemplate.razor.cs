using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Admin;

public partial class UsersTemplate
{
    private bool _editing;
    private string _newName = "";
    private string _newEmail = "";
    private string? _result;

    private void OpenEditor()
    {
        _editing = true;
        _newName = _newEmail = "";
        _result = null;
    }

    private void Save()
    {
        var name = _newName.Trim();
        var email = _newEmail.Trim();
        if (name.Length == 0 || !System.Net.Mail.MailAddress.TryCreate(email, out _)
            || _users.Any(user => string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase)))
        {
            _result = "Informe um nome e um e-mail válido ainda não cadastrado.";
            return;
        }

        _users = [new(name, email, name[..1].ToUpperInvariant(), "Operador", "Ativo", StatusBadgeKind.Good, "agora"), .. _users];
        _editing = false;
        _result = "Usuário adicionado apenas nesta demonstração.";
    }

    private record UserRow(string Name, string Email, string Initials, string Role, string Status, StatusBadgeKind StatusKind, string LastAccess);

    private List<UserRow> _users = new()
    {
        new("Marina Tavares", "marina@forno.com.br", "MT", "Administrador", "Ativo", StatusBadgeKind.Good, "há 2 min"),
        new("Diego Antunes", "diego@forno.com.br", "DA", "Gerente", "Ativo", StatusBadgeKind.Good, "há 1 h"),
        new("Carla Menezes", "carla@forno.com.br", "CM", "Operador", "Bloqueado", StatusBadgeKind.Danger, "há 3 dias"),
        new("Rafael Lima", "rafael@forno.com.br", "RL", "Operador", "Pendente", StatusBadgeKind.Warn, "—"),
        new("Beatriz Souza", "bia@forno.com.br", "BS", "Gerente", "Ativo", StatusBadgeKind.Good, "ontem"),
        new("Lucas Pereira", "lucas@forno.com.br", "LP", "Operador", "Convidado", StatusBadgeKind.Accent, "—"),
        new("Ana Ribeiro", "ana@forno.com.br", "AR", "Operador", "Ativo", StatusBadgeKind.Good, "há 5 h"),
        new("Pedro Gomes", "pedro@forno.com.br", "PG", "Financeiro", "Ativo", StatusBadgeKind.Good, "há 20 min"),
    };
}
