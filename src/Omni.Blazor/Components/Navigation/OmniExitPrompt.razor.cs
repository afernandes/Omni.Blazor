using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace Omni.Blazor.Components;

public partial class OmniExitPrompt
{
    /// <summary>Predicate that gates the prompt: navigation is intercepted only while it returns true. When null, the prompt is always active.</summary>
    [Parameter] public Func<bool>? When { get; set; }
    /// <summary>Title of the confirmation dialog (DialogService path only).</summary>
    [Parameter] public string? Title { get; set; }
    /// <summary>Body message of the confirmation prompt (used by both the dialog and the native window.confirm).</summary>
    [Parameter] public string? Text { get; set; }
    /// <summary>Label of the confirm (leave) button in the dialog.</summary>
    [Parameter] public string? ConfirmText { get; set; }
    /// <summary>Label of the cancel (stay) button in the dialog.</summary>
    [Parameter] public string? CancelText { get; set; }
    /// <summary>When true, uses the browser's native window.confirm instead of the Omni DialogService for in-app navigation. Default false.</summary>
    [Parameter] public bool UseNativePrompt { get; set; }

    private readonly string _id = $"ep-{Guid.NewGuid():N}";
    private IDisposable? _locationHandle;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _beforeUnloadActive;
    private bool _disposed;

    protected override void OnInitialized()
    {
        // Intercepting Blazor route changes is free — register once and let the
        // handler short-circuit when When() is false. This avoids tearing the
        // handler down and rebuilding it on every parameter toggle.
        _locationHandle = Nav.RegisterLocationChangingHandler(OnLocationChanging);
    }

    protected override async Task OnParametersSetAsync()
    {
        if (_disposed) return;
        var shouldGuard = When?.Invoke() ?? true;
        await SyncBeforeUnload(shouldGuard);
    }

    private async ValueTask SyncBeforeUnload(bool shouldGuard)
    {
        await _gate.WaitAsync();
        try
        {
            if (_disposed || shouldGuard == _beforeUnloadActive) return;
            await NavigationJS.InvokeVoidAsync(shouldGuard ? "enableExitPrompt" : "disableExitPrompt", _id);
            _beforeUnloadActive = shouldGuard;
        }
        catch (InvalidOperationException) { }
        catch (JSDisconnectedException) { }
        finally
        {
            _gate.Release();
        }
    }

    private async ValueTask OnLocationChanging(LocationChangingContext context)
    {
        if (_disposed) return;
        var shouldGuard = When?.Invoke() ?? true;
        if (!shouldGuard) return;

        bool? confirmed;
        if (UseNativePrompt)
        {
            try { confirmed = await CoreJS.InvokeAsync<bool>("confirm", Text ?? Texts.ExitWithoutSavingMessage); }
            catch (Exception error) when (error is InvalidOperationException or JSException or JSDisconnectedException or OperationCanceledException)
            {
                confirmed = false;
            }
        }
        else
        {
            confirmed = await Dialogs.Confirm(
                Text ?? Texts.ExitWithoutSavingMessage,
                Title ?? Texts.ExitWithoutSavingTitle,
                new Models.ConfirmOptions
                {
                    OkButtonText = ConfirmText ?? Texts.ExitWithoutSaving,
                    CancelButtonText = CancelText ?? Texts.ContinueEditing,
                    Icon = "alert-triangle"
                });
        }

        if (confirmed != true)
        {
            context.PreventNavigation();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        _locationHandle?.Dispose();
        _locationHandle = null;
        await _gate.WaitAsync();
        try
        {
            if (_beforeUnloadActive) await NavigationJS.InvokeVoidAsync("disableExitPrompt", _id);
        }
        catch (InvalidOperationException) { }
        catch (JSDisconnectedException) { }
        finally
        {
            _gate.Dispose();
        }
    }
}
