using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class DataFormExample
{
    private readonly PlaygroundContact _contact = new();
    private string _result = "";
    private void Submitted() => _result = $"Cadastro de {_contact.Nome} validado.";
    private void Invalid() => _result = "Revise os campos.";
}
