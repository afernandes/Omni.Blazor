using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class DataGridFormExample
{
    private static readonly DataGridFormSchema<PlaygroundContact, Guid> ContactSchema =
        DataGridFormSchema<PlaygroundContact, Guid>.Create(crud => crud
            .Key(c => c.Id)
            .Form(DataFormSchema<PlaygroundContact>.Create(form => form
                .AutoGenerateFields(false)
                .Field(c => c.Nome, field => field.Required())
                .Field(c => c.Email, field => field.Label("E-mail"))))
            .Grid(grid => grid.AutoColumnsFromForm(false).Column(c => c.Nome).Column(c => c.Email))
            .Create(create => create.Factory(() => new PlaygroundContact()).Title("Novo contato"))
            .Edit(edit => edit.Clone(c => new PlaygroundContact { Id = c.Id, Nome = c.Nome, Email = c.Email })
                .Title(c => $"Editar {c.Nome}"))
            .Delete(delete => delete.Confirm(c => $"Excluir {c.Nome}?")));
    private readonly List<PlaygroundContact> _contacts = [new() { Nome = "Ana", Email = "ana@example.org" }];
    private string _result = "";
    private void Completed() => _result = $"Contatos: {_contacts.Count}";
}
