using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Auth;

public partial class RegisterTemplate
{
    private string? _message;
    private void Simulate() => _message = _terms && !string.IsNullOrWhiteSpace(_name) && !string.IsNullOrWhiteSpace(_email) && !string.IsNullOrWhiteSpace(_pw) ? "Cadastro simulado." : "Preencha os campos e aceite os termos.";

    private string _name = "";
    private string _email = "";
    private string _pw = "";
    private bool _terms;
}
