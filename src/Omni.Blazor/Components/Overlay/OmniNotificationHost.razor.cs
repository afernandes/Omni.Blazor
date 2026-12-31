using Omni.Blazor.Models;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniNotificationHost
{
    protected override void OnInitialized() => Notif.OnChange += Refresh;
    private NotificationEntry? _hovered;
    private NotificationEntry? _focused;
    private bool _disposed;

    public void Dispose()
    {
        _disposed = true;
        Notif.OnChange -= Refresh;
        if (_hovered is not null) Notif.SetPaused(_hovered, false);
        if (_focused is not null) Notif.SetPaused(_focused, false);
        _hovered = _focused = null;
    }

    private void Refresh() => ObserveTask(InvokeAsync(() =>
    {
        if (_disposed) return;
        var entries = Notif.Entries;
        if (_hovered is not null && !entries.Contains(_hovered)) _hovered = null;
        if (_focused is not null && !entries.Contains(_focused)) _focused = null;
        StateHasChanged();
    }), "OmniNotificationHost.Refresh");

    private void Track(ref NotificationEntry? slot, NotificationEntry entry, bool active)
    {
        if (_disposed || entry.Duration <= 0 || (!active && slot != entry)) return;
        var previous = slot;
        slot = active ? entry : null;
        if (previous is not null && previous != _hovered && previous != _focused)
            Notif.SetPaused(previous, false);
        if (active) Notif.SetPaused(entry, true);
    }

    private void OnClick(NotificationEntry entry)
    {
        var message = entry.Message;
        message.OnClick?.Invoke(message);
        if (message.CloseOnClick) Notif.Dismiss(entry);
    }

    private string CloseLabel(NotificationMessage message)
    {
        var label = string.IsNullOrWhiteSpace(message.Summary) ? message.Detail : message.Summary;
        return string.IsNullOrWhiteSpace(label) ? Texts.Close : $"{Texts.Close} — {label}";
    }

    private string HostCss => CssBuilder.Default("omni-toast-host").AddClass(Notif.Position switch
    {
        NotificationPosition.TopLeft     => "omni-toast-host-top-left",
        NotificationPosition.BottomRight => "omni-toast-host-bot-right",
        NotificationPosition.BottomLeft  => "omni-toast-host-bot-left",
        _ => ""
    }).AddClass(Class).Build();

    private static string ToastCss(NotificationMessage m) => CssBuilder.Default("omni-toast").AddClass(m.Severity switch
    {
        NotificationSeverity.Info    => "omni-toast-info",
        NotificationSeverity.Success => "omni-toast-success",
        NotificationSeverity.Warning => "omni-toast-warn",
        NotificationSeverity.Error   => "omni-toast-error",
        _ => "omni-toast-info"
    }).Build();

    private static string IconFor(NotificationSeverity s) => s switch
    {
        NotificationSeverity.Success => "check-circle",
        NotificationSeverity.Warning => "alert-triangle",
        NotificationSeverity.Error   => "alert-circle",
        _ => "info"
    };
}
