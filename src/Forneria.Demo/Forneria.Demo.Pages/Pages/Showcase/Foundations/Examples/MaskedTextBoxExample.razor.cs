using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class MaskedTextBoxExample
{
    private string? _code;
    private void TextChanged(string? value) => _code = value;
}
