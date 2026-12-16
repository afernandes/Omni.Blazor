using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Auth;

public partial class ResetPasswordTemplate
{
    private string? _message;
    private void Simulate() => _message = !string.IsNullOrWhiteSpace(_pw) && _pw == _pw2 ? "Redefinição simulada." : "Preencha duas senhas iguais.";

    private string _pw = "";
    private string _pw2 = "";
    private string? _confirmError =>
        !string.IsNullOrEmpty(_pw2) && _pw2 != _pw ? "As senhas não conferem." : null;
}
