using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Feedback;

public partial class TooltipPage : IDisposable
{
    private const string Reason = "Conclua a revisão antes de publicar.";
    private ElementReference _anchor;
    private bool _hovered;
    private bool _focused;

    private void ShowReason()
    {
        _hovered = true;
        Tooltip.OpenAnchored(_anchor, Reason);
    }

    private void Focus()
    {
        _focused = true;
        Tooltip.OpenAnchored(_anchor, Reason);
    }

    private void Leave()
    {
        _hovered = false;
        if (!_focused) CloseReason();
    }

    private void Blur()
    {
        _focused = false;
        if (!_hovered) CloseReason();
    }

    private void HandleKey(KeyboardEventArgs args)
    {
        if (args.Key == "Escape") CloseReason();
    }

    private void CloseReason()
    {
        if (Tooltip.Text == Reason) Tooltip.Close();
    }

    public void Dispose() => CloseReason();

    [Inject] private TooltipService Tooltip { get; set; } = default!;

    private void ShowTooltip(MouseEventArgs e, string text)
        => Tooltip.Open(e.ClientX, e.ClientY, text);
}
