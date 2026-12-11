using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Display;

internal sealed class ExemploComparacaoTexto(string titulo, string descricao, string antes, string depois,
    DiffGranularity granularidade, bool ladoALado = false)
{
    internal string Titulo { get; } = titulo;
    internal string Descricao { get; } = descricao;
    internal string Antes { get; set; } = antes;
    internal string Depois { get; set; } = depois;
    internal DiffGranularity Granularidade { get; set; } = granularidade;
    internal bool LadoALado { get; set; } = ladoALado;
}
