using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class DataFormWizardExample
{
    private readonly PlaygroundContact _contact = new();
    private string _result = "";
    private void Submitted() => _result = $"Cadastro de {_contact.Nome} validado.";

    private static readonly DataFormWizardSchema<PlaygroundContact> ContactSteps =
        DataFormWizardSchema<PlaygroundContact>.Create(wizard => wizard
            .Step("nome", "Identificação", DataFormSchema<PlaygroundContact>.Create(form => form
                .AutoGenerateFields(false)
                .Field(model => model.Nome, field => field.Label("Nome").Required("Informe o nome."))))
            .Step("email", "Contato", DataFormSchema<PlaygroundContact>.Create(form => form
                .AutoGenerateFields(false)
                .Field(model => model.Email, field => field.Label("E-mail").Email().Required("Informe o e-mail.")))));
}
