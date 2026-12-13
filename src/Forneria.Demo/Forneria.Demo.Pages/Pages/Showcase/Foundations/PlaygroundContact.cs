using System.ComponentModel.DataAnnotations;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public sealed class PlaygroundContact
{
    [Required(ErrorMessage = "Informe o nome.")]
    public string Nome { get; set; } = "";

    [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
    public string? Email { get; set; }
}
