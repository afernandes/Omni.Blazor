using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Admin;

public partial class SessionsTemplate
{
    private record SessionRow(string User, string Initials, string Device, string Ip, string Location, string When, bool Current);

    private readonly List<SessionRow> _rows = new()
    {
        new("Marina Tavares", "MT", "Chrome · Windows", "189.45.12.7", "São Paulo", "agora", true),
        new("Diego Antunes", "DA", "Safari · macOS", "200.158.4.91", "Curitiba", "há 12 min", false),
        new("Carla Menezes", "CM", "Chrome · Android", "189.45.12.7", "São Paulo", "há 1 h", false),
        new("Rafael Lima", "RL", "Edge · Windows", "177.92.18.40", "Rio de Janeiro", "há 3 h", false),
        new("Beatriz Souza", "BS", "Chrome · macOS", "200.158.4.91", "Curitiba", "há 5 h", false),
        new("Ana Ribeiro", "AR", "Firefox · Linux", "191.5.44.10", "Belo Horizonte", "ontem", false),
    };
}
