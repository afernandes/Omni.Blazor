using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Inputs;

public partial class VirtualKeyboardPage
{
    private string? _consulta;
    private decimal _quantidade;
    private string? _codigo;
    private string? _nome;
    private string? _notas;
    private string? _senha;

    private string _busca = string.Empty;
    private string _pin = string.Empty;
    private string _email = string.Empty;
    private string _peso = string.Empty;
    private string _travado = "123";
    private string? _pesoConfirmado;

    private void ConfirmarPeso() =>
        _pesoConfirmado = string.IsNullOrWhiteSpace(_peso) ? null : _peso;

    private static readonly VirtualKeyboardLayout PadBalanca = new()
    {
        Name = "Balanca",
        Rows =
        [
            new() { Keys = [new() { Text = "7" }, new() { Text = "8" }, new() { Text = "9" }] },
            new() { Keys = [new() { Text = "4" }, new() { Text = "5" }, new() { Text = "6" }] },
            new() { Keys = [new() { Text = "1" }, new() { Text = "2" }, new() { Text = "3" }] },
            new()
            {
                Keys =
                [
                    new() { Text = "0" },
                    new() { Text = "," },
                    new() { Kind = VirtualKeyboardKeyKind.Backspace, Label = "⌫" }
                ]
            },
            new()
            {
                Keys = [new() { Kind = VirtualKeyboardKeyKind.Enter, Label = "Confirmar peso", Width = 3 }]
            }
        ]
    };
}
