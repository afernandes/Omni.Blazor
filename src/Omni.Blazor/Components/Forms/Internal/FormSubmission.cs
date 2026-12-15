using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Components;

/// <summary>Tracks a single submit attempt under the owning form's validation lock.</summary>
internal sealed class FormSubmission(EditContext context, CancellationToken cancellationToken)
{
    public EditContext Context { get; } = context;

    public bool IsInvokingCallback { get; private set; }

    // A cancellation can invalidate validation, but cannot undo a save already started.
    public bool Blocks(EditContext next)
        => ReferenceEquals(Context, next) && (IsInvokingCallback || !cancellationToken.IsCancellationRequested);

    public void BeginCallback() => IsInvokingCallback = true;
}
