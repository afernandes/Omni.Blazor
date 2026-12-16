namespace Forneria.Demo.Pages.Layout;

public partial class AppShellTop
{
    private void OpenEntry(string name)
    {
        if (name == "Cardápio digital")
            Navigation.NavigateTo("cardapio");
        else
            Toast.Info(name, "Entrada ilustrativa da demonstração.");
    }
}
