using Microsoft.JSInterop;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

internal sealed class PendingSignatureRuntime : IJSRuntime
{
    private readonly TaskCompletionSource _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public DotNetObjectReference<OmniSignaturePad>? Receiver { get; private set; }

    public void Finish() => _pending.TrySetResult();

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public async ValueTask<TValue> InvokeAsync<TValue>(
        string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier != "omniBlazor.signaturePad.create")
            throw new InvalidOperationException(identifier);

        Receiver = (DotNetObjectReference<OmniSignaturePad>)args![1]!;
        await _pending.Task.WaitAsync(cancellationToken);
        return default!;
    }
}
