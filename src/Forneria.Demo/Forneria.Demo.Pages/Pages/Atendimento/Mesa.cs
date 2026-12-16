namespace Forneria.Demo.Pages.Pages.Atendimento;

internal sealed record Mesa(string Numero, string State, string StatusLabel,
                   bool IsOpen, string Time, decimal Total, int Seats,
                   bool Selected = false);
