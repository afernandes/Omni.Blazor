using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Admin;

public partial class PermissionsTemplate
{
    private string? _message;
    public record PermNode(string Name, string Icon, string? Key = null, List<PermNode>? Children = null);

    private readonly List<PermNode> _perms = new()
    {
        new("Cadastros", "database", null, new()
        {
            new("Visualizar", "", "cadastros.view"),
            new("Criar", "", "cadastros.create"),
            new("Editar", "", "cadastros.edit"),
            new("Excluir", "", "cadastros.delete"),
        }),
        new("Pedidos", "package", null, new()
        {
            new("Visualizar", "", "pedidos.view"),
            new("Criar", "", "pedidos.create"),
            new("Cancelar", "", "pedidos.cancel"),
            new("Reembolsar", "", "pedidos.refund"),
        }),
        new("Relatórios", "bar-chart", null, new()
        {
            new("Visualizar", "", "reports.view"),
            new("Exportar", "", "reports.export"),
        }),
        new("Configurações", "settings", null, new()
        {
            new("Visualizar", "", "settings.view"),
            new("Editar", "", "settings.edit"),
        }),
    };

    private IEnumerable<object> _checked = new List<object>();

    protected override void OnInitialized() => ResetSelection();

    private void ResetSelection()
    {
        // Pre-check a few leaves → their parent groups render indeterminate.
        _checked = new List<object>
        {
            _perms[0].Children![0],   // cadastros.view
            _perms[1].Children![0],   // pedidos.view
            _perms[1].Children![1],   // pedidos.create
        };
    }

    private int TotalLeaves => _perms.SelectMany(g => g.Children!).Count();
    private int CheckedLeaves => _checked.OfType<PermNode>().Count(n => n.Children is null);

    private object[]? _saved;

    private void Restore()
    {
        if (_saved is null)
            ResetSelection();
        else
            _checked = _saved.ToArray();
        _message = "Seleção restaurada.";
    }

    private void Save()
    {
        _saved = _checked.ToArray();
        _message = "Permissões salvas nesta demonstração.";
    }

    private void MarkAll() => _checked = _perms.SelectMany(g => g.Children!).Cast<object>().ToList();
    private void ClearAll() => _checked = new List<object>();
}
