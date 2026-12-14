using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class PropertyGridExample
{
    private readonly PlaygroundContact _contact = new();
    private OmniPropertyGrid<PlaygroundContact>? _grid;
    private string _result = "";
    private void Submitted() => _result = $"Cadastro de {_contact.Nome} validado.";
    private void Invalid() => _result = "Revise os campos.";
}
