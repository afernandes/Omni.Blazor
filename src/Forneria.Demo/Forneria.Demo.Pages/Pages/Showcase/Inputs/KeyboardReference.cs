using System.ComponentModel.DataAnnotations;

namespace Forneria.Demo.Pages.Pages.Showcase.Inputs;

public sealed class KeyboardReference
{
    [Required(ErrorMessage = "Informe a referência.")]
    public string? Code { get; set; }
}
