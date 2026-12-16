namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

public partial class AccountScreen
{
    private string _email = "ana@example.test";
    private string _code = "";
    private string _name = "Ana";
    private string _draft = "";
    private string _message = "";
    private bool _signedIn;

    private void SignIn()
    {
        _signedIn = _email.Trim().Equals("ana@example.test", StringComparison.OrdinalIgnoreCase) && _code == "246810";
        _message = _signedIn ? "Sessão de demonstração iniciada." : "Confira os dados de teste.";
        _draft = _name;
        _code = "";
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_draft))
        {
            _message = "Informe um nome.";
            return;
        }
        _name = _draft.Trim();
        _message = "Perfil atualizado.";
    }

    private void SignOut()
    {
        _signedIn = false;
        _message = "Sessão encerrada.";
    }
}
