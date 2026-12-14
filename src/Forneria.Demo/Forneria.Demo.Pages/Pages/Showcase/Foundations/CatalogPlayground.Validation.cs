using System.Globalization;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private const string PostalPattern = "^[0-9]{5}-[0-9]{3}$";
    private string _reference = "Ana";
    private int _quantity;
    private int _lower;
    private int _upper;

    private string? ValidationHint => _name switch
    {
        "OmniRangeValidator" => $"Informe um número entre {LowerLimit} e {UpperLimit}, inclusive.",
        "OmniRegexValidator" => Get("Pattern") == PostalPattern ? "Exemplo de CEP · 12345-678" : "Exemplo de código · AB123",
        "OmniCustomValidator" => "O código deve começar com OM-.",
        "OmniDataAnnotationValidator" or "OmniValidationMessage" => "O nome do contato é obrigatório.",
        _ => null
    };

    private int LowerLimit
    {
        get => _lower;
        set
        {
            _lower = Math.Clamp(value, -999, 999);
            UpperLimit = _upper;
        }
    }

    private int UpperLimit
    {
        get => _upper;
        set => _upper = Math.Clamp(value, LowerLimit, 999);
    }

    private void StepSelected(int index) => Update("ActiveStepIndex", index.ToString(CultureInfo.InvariantCulture));
    private static bool AcceptCode(string? value) => value?.StartsWith("OM-", StringComparison.Ordinal) == true;

    private static readonly DataFormWizardSchema<PlaygroundContact> ContactSteps =
        DataFormWizardSchema<PlaygroundContact>.Create(wizard => wizard
            .Step("nome", "Identificação", DataFormSchema<PlaygroundContact>.Create(form => form
                .AutoGenerateFields(false)
                .Field(model => model.Nome, field => field.Label("Nome").Required("Informe o nome."))))
            .Step("email", "Contato", DataFormSchema<PlaygroundContact>.Create(form => form
                .AutoGenerateFields(false)
                .Field(model => model.Email, field => field.Label("E-mail").Email().Required("Informe o e-mail.")))));
}
