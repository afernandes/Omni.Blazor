using Microsoft.JSInterop;

namespace Omni.Blazor.Tests.Services;

/// <summary>Models the live Escape registration without keeping a history of disposed receivers.</summary>
internal sealed class OverlayRegistrationRuntime : IJSRuntime
{
    private string? _id;

    public DotNetObjectReference<OmniPopover>? Receiver { get; private set; }
    public int Removals { get; private set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (identifier == "omniBlazor.registerEsc")
        {
            Assert.Null(Receiver);
            _id = Assert.IsType<string>(args![0]);
            Receiver = Assert.IsType<DotNetObjectReference<OmniPopover>>(args[1]);
        }
        else if (identifier == "omniBlazor.unregisterEsc" && Equals(_id, args![0]))
        {
            Receiver = null;
            _id = null;
            Removals++;
        }
        return ValueTask.FromResult(default(TValue)!);
    }
}
