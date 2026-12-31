using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Feedback;

public partial class NotificationPage : IDisposable
{
    private NotificationMessage? _request;
    [Inject] private DialogService Dialog { get; set; } = default!;
    private ConfirmOptions? _review;

    private void RequestReview(MouseEventArgs args)
    {
        if (_request is not null && Toast.Messages.Contains(_request)) return;
        _request = new NotificationMessage
        {
            Summary = "Revisar envio",
            Detail = "Confira o pedido antes de confirmar.",
            Duration = 0,
            CloseOnClick = false,
            OnClick = Review
        };
        Toast.Notify(_request);
    }

    public void Dispose()
    {
        if (_request is not null && Toast.Messages.Contains(_request)) Toast.Remove(_request);
        _request = null;
    }

    private void Review(NotificationMessage message)
    {
        if (_review is not null || message != _request) return;
        var options = new ConfirmOptions
        {
            // Focus returns before the awaited continuation runs on WebAssembly.
            // Accept a new activation as soon as this dialog agrees to close.
            CanClose = () =>
            {
                _review = null;
                return Task.FromResult(true);
            }
        };
        _review = options;
        ObserveTask(TrackReviewAsync(message, options), nameof(TrackReviewAsync));
    }

    private async Task TrackReviewAsync(NotificationMessage message, ConfirmOptions options)
    {
        try
        {
            if (await Dialog.Confirm("Confirmar o envio de exemplo?", options) == true && _request == message)
                Toast.Remove(message);
        }
        finally
        {
            if (_review == options) _review = null;
        }
    }

    [Inject] private NotificationService Toast { get; set; } = default!;

    private readonly IEnumerable<OmniSegmentedControl<NotificationPosition>.Item> positions = new[]
    {
        new OmniSegmentedControl<NotificationPosition>.Item(NotificationPosition.TopRight,    "↗ Top right"),
        new OmniSegmentedControl<NotificationPosition>.Item(NotificationPosition.TopLeft,     "↖ Top left"),
        new OmniSegmentedControl<NotificationPosition>.Item(NotificationPosition.BottomRight, "↘ Bot right"),
        new OmniSegmentedControl<NotificationPosition>.Item(NotificationPosition.BottomLeft,  "↙ Bot left"),
    };
}
