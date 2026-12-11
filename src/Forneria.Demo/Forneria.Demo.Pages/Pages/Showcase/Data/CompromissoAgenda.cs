using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Data;

internal sealed record CompromissoAgenda
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public DateTime Inicio { get; set; }
    public DateTime Fim { get; set; }
    public RecurrenceRule Recorrencia { get; set; } = new(DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime), new(9, 0), RecurrenceFrequency.Weekly, Count: 1);
}
