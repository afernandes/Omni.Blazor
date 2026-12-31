using Microsoft.Extensions.DependencyInjection;

namespace Omni.Blazor.Tests.Components.Overlay;

/// <summary>
/// Behavioural contract for <see cref="OmniNotificationHost"/>: empty when no
/// toasts queued, renders a toast container with the per-position host modifier
/// and per-severity toast modifier when <c>NotificationService</c> pushes a
/// message.
/// </summary>
public class OmniNotificationHostTests : TestContextBase
{
    [Fact]
    public async Task Close_ReusedMessage_PreservesIndependentLifetimeAndAccessibleName()
    {
        var service = Services.GetRequiredService<NotificationService>();
        var cut = Render<OmniNotificationHost>();
        var shared = new NotificationMessage { Summary = "Update", Duration = 0 };
        await cut.InvokeAsync(() => service.Notify(shared));
        shared.Duration = 60000;
        await cut.InvokeAsync(() => service.Notify(shared));
        var toasts = cut.FindAll(".omni-toast");
        Assert.Equal(2, toasts.Count);
        Assert.Null(toasts[0].QuerySelector(".omni-toast-progress"));
        Assert.NotNull(toasts[1].QuerySelector(".omni-toast-progress"));
        var close = cut.FindAll(".omni-toast-close")[1];
        Assert.False(string.IsNullOrWhiteSpace(close.GetAttribute("aria-label")));
        close.Click();
        Assert.Single(service.Messages);
        Assert.Empty(cut.FindAll(".omni-toast-progress"));
    }

    [Fact]
    public void Renders_nothing_when_no_messages()
    {
        var cut = Render<OmniNotificationHost>();

        Assert.Empty(cut.FindAll(".omni-toast-host"));
        Assert.Empty(cut.FindAll(".omni-toast"));
    }

    [Fact]
    public async Task Renders_toast_when_service_pushes_message()
    {
        var notif = Services.GetRequiredService<NotificationService>();
        var cut = Render<OmniNotificationHost>();

        notif.Info("Hello", "World", duration: 0);
        await cut.InvokeAsync(() => { /* let OnChange propagate */ });

        var host = cut.Find(".omni-toast-host");
        Assert.NotNull(host);
        var toast = cut.Find(".omni-toast");
        Assert.Equal("status", toast.GetAttribute("role"));
        Assert.Contains("omni-toast-info", toast.ClassName);
        Assert.Contains("Hello", toast.TextContent);
    }

    [Fact]
    public async Task Severity_maps_to_modifier_class()
    {
        var notif = Services.GetRequiredService<NotificationService>();
        var cut = Render<OmniNotificationHost>();

        notif.Error("Oops", duration: 0);
        await cut.InvokeAsync(() => { });

        Assert.Equal("alert", cut.Find(".omni-toast").GetAttribute("role"));
        Assert.Contains("omni-toast-error", cut.Find(".omni-toast").ClassName);
    }

    [Fact]
    public async Task Position_ChangedWithVisibleNotifications_RepositionsOnce()
    {
        var service = Services.GetRequiredService<NotificationService>();
        service.Info("Saved", duration: 0);
        var cut = Render<OmniNotificationHost>();
        var count = cut.RenderCount;
        await cut.InvokeAsync(() => service.Position = NotificationPosition.BottomLeft);
        await cut.InvokeAsync(() => service.Position = NotificationPosition.BottomLeft);
        Assert.Single(cut.FindAll(".omni-toast-host-bot-left"));
        Assert.Equal(count + 1, cut.RenderCount);
    }

    [Fact]
    public async Task Pause_OverlappingFocusAndHover_ResumesOnHostDisposal()
    {
        var service = Services.GetRequiredService<NotificationService>();
        var cut = Render<OmniNotificationHost>();
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await cut.InvokeAsync(() => service.Notify(new NotificationMessage
        {
            Duration = 400,
            OnClose = _ => closed.TrySetResult()
        }));
        var toast = cut.Find(".omni-toast");
        toast.MouseEnter();
        toast.FocusIn();
        toast.MouseLeave();
        await Task.Delay(500, Xunit.TestContext.Current.CancellationToken);
        Assert.Single(service.Messages);
        await cut.InvokeAsync(cut.Instance.Dispose);
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        Assert.Empty(service.Messages);
    }
}
