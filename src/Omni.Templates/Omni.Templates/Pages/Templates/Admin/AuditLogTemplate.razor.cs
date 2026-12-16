using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Admin;

public partial class AuditLogTemplate
{
    private record AuditRow(string User, string Result, StatusBadgeKind Kind, string Ip, string Device, string When);

    private readonly List<AuditRow> _rows = new()
    {
        new("marina@forno.com.br", "Sucesso", StatusBadgeKind.Good, "189.45.12.7", "Chrome · Windows", "14/06 19:42"),
        new("diego@forno.com.br", "Sucesso", StatusBadgeKind.Good, "200.158.4.91", "Safari · macOS", "14/06 18:10"),
        new("desconhecido", "Falha", StatusBadgeKind.Danger, "45.231.90.2", "Firefox · Linux", "14/06 17:58"),
        new("carla@forno.com.br", "Bloqueado", StatusBadgeKind.Warn, "189.45.12.7", "Chrome · Android", "14/06 17:55"),
        new("rafael@forno.com.br", "Sucesso", StatusBadgeKind.Good, "177.92.18.40", "Edge · Windows", "14/06 16:22"),
        new("desconhecido", "Falha", StatusBadgeKind.Danger, "45.231.90.2", "curl", "14/06 16:21"),
        new("bia@forno.com.br", "Sucesso", StatusBadgeKind.Good, "200.158.4.91", "Chrome · macOS", "14/06 15:03"),
        new("pedro@forno.com.br", "Sucesso", StatusBadgeKind.Good, "189.45.12.7", "Chrome · Windows", "14/06 14:40"),
    };
}
