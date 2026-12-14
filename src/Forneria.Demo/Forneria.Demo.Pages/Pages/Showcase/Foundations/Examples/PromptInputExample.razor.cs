using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class PromptInputExample
{
    private string _draft = "";
    private string _status = "";

    private void Send(string text) => _status = $"Enviado localmente · {text.Length} caracteres";
}
