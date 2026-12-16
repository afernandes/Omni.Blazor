using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Auth;

public partial class LoginTemplate
{
    private string _email = "";
    private string _password = "";
    private bool _remember = true;
    private string? _result;

    private void SignIn()
    {
        _result = string.IsNullOrWhiteSpace(_email) || string.IsNullOrWhiteSpace(_password)
            ? "Informe e-mail e senha fictícios."
            : "Entrada simulada. Nenhuma sessão foi criada.";
        _password = "";
    }
}
