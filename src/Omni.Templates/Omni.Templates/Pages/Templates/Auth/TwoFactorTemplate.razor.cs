using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Auth;

public partial class TwoFactorTemplate
{
    private string _code2fa = "";
    private bool _trust;
    private string? _result;

    private void Verify()
    {
        _result = _code2fa.Length == 6 ? "Verificação simulada." : "Preencha os seis dígitos.";
    }
}
