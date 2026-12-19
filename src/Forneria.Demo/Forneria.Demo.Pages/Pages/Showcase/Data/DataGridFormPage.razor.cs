using System.Globalization;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Data;

public partial class DataGridFormPage
{
    private readonly List<ClienteCadastro> _clientesRecuperacao =
        [new() { Id = Guid.NewGuid(), Nome = "Ana", Versao = 1 }];
    private DataGridFormRecoveryEntry<ClienteCadastro, Guid>? _rascunho;
    private DataGridFormRecovery<ClienteCadastro, Guid>? _recuperacao;

    private static readonly DataGridFormSchema<ClienteCadastro, Guid> EsquemaRecuperacao =
        DataGridFormSchema<ClienteCadastro, Guid>.Create(crud => crud
            .Key(cliente => cliente.Id)
            .Form(DataFormSchema<ClienteCadastro>.Create(form => form.AutoGenerateFields(false)
                .Field(cliente => cliente.Nome, field => field.Label("Nome").Required("Informe o nome."))))
            .Grid(grid => grid.AutoColumnsFromForm(false).Column(cliente => cliente.Nome))
            .Edit(edit => edit.Clone(cliente => cliente.Copiar())
                .Presentation(DataGridFormPresentation.Inline)));

    private static string VersaoCliente(ClienteCadastro cliente)
        => cliente.Versao.ToString(CultureInfo.InvariantCulture);

    private void RecriarFormulario()
    {
        var slot = new DataGridFormRecovery<ClienteCadastro, Guid>(
            cliente => new ClienteCadastro { Id = cliente.Id, Nome = cliente.Nome, Versao = cliente.Versao },
            TimeSpan.FromMinutes(10))
        {
            CheckpointChanged = copia => _rascunho = copia
        };
        if (_rascunho is not null && !slot.TryImport(_rascunho)) _rascunho = null;
        _recuperacao = slot;
    }
}
