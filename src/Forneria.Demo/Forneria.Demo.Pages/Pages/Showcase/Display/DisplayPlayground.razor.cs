using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Display;

public partial class DisplayPlayground
{
    [Parameter, EditorRequired] public string Kind { get; set; } = string.Empty;

    private NotificationSeverity _severity = NotificationSeverity.Info;
    private int _percent = 65;

    private string Progress => $"<OmniProgress Value=\"{_percent}\" Variant=\"BadgeVariant.Good\" />";
    private string Snippet => Kind switch
    {
        "alert" => $"<OmniAlert Severity=\"NotificationSeverity.{_severity}\" Title=\"Atualização do pedido\" />",
        "card" => $"<OmniCard>\n    <p>Separação do pedido · {_percent}%</p>\n    {Progress}\n</OmniCard>",
        _ => Progress
    };
}
