using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Omni.Blazor.Components;

public partial class OmniChat
{
    /// <summary>Presentation time zone. Null preserves host-local defaults and existing civil dates.</summary>
    [Parameter] public TimeZoneInfo? DisplayTimeZone { get; set; }

    /// <summary>Clock for the current instant. Defaults to the system clock.</summary>
    [Parameter] public TimeProvider Clock { get; set; } = TimeProvider.System;

    private DateTime DisplayTimestamp(DateTime value)
        => DisplayTimeZone is null || value.Kind == DateTimeKind.Unspecified
            ? value
            : TimeZoneInfo.ConvertTimeFromUtc(value.ToUniversalTime(), DisplayTimeZone);

    private DateTime NewTimestamp()
    {
        var instant = Clock.GetUtcNow();
        return DisplayTimeZone is null ? instant.LocalDateTime : instant.UtcDateTime;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Volatile.Read(ref _disposeState) != 0) return;

        if (firstRender)
        {
            // Keep ownership local while the lazy import can still serialize the receiver.
            var receiver = DotNetObjectReference.Create(this);
            try
            {
                await JS.InvokeVoidAsync("chatEnterToSend", _inputRef, receiver);
            }
            catch (Exception error) when (Volatile.Read(ref _disposeState) != 0 &&
                                          error is JSException or OperationCanceledException or ObjectDisposedException)
            {
                receiver.Dispose();
                return;
            }
            catch
            {
                receiver.Dispose();
                throw;
            }

            Interlocked.Exchange(ref _selfRef, receiver);
            if (Volatile.Read(ref _disposeState) != 0)
            {
                ReleaseReceiver();
                return;
            }
        }

        if (firstRender || _messages.Count != _lastCount)
        {
            _lastCount = _messages.Count;
            await ScrollToBottomAsync();
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposeState, 1) != 0) return;

        Interlocked.Exchange(ref _typingTimer, null)?.Dispose();
        ReleaseReceiver();
        GC.SuppressFinalize(this);
    }

    private void ReleaseReceiver()
    {
        var receiver = Interlocked.Exchange(ref _selfRef, null);
        if (receiver is not null)
            ObserveTask(DetachAsync(receiver), "OmniChat.Detach");
    }

    private async Task DetachAsync(DotNetObjectReference<OmniChat> receiver)
    {
        try
        {
            await JS.InvokeVoidAsync("chatDetach", _inputRef);
        }
        catch (Exception error) when (error is JSDisconnectedException or OperationCanceledException or ObjectDisposedException)
        {
            // The circuit or its scoped module has already closed.
        }
        finally
        {
            receiver.Dispose();
        }
    }
}
