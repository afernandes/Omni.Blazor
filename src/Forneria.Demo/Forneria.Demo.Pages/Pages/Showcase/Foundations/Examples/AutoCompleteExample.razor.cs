using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class AutoCompleteExample
{
    private static readonly string[] Cities = ["Recife", "Curitiba", "Manaus", "Belém", "Fortaleza"];
    private string? SelectedCity { get; set; }
    private void TextChanged(string? value) => SelectedCity = value;
}
