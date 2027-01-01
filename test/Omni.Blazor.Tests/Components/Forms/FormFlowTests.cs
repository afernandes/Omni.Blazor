using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Forms;

public sealed class FormFlowTests : TestContextBase
{
    [Fact]
    public async Task SubmitAsync_SynchronousValidatorThrows_ClearsPartialStoreAndAllowsRetry()
    {
        var context = new EditContext(new FormFlowModel());
        var external = new ValidationMessageStore(context);
        var field = context.Field(nameof(FormFlowModel.Nome));
        external.Add(field, "External");
        var attempts = 0;
        var submitted = 0;
        var cut = Render<OmniForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.Validation, (_, store) =>
            {
                if (++attempts != 1) return;
                store.Add(field, "Partial");
                throw new InvalidOperationException("Failed");
            })
            .Add(c => c.OnValidSubmit, _ => submitted++)
            .AddChildContent("body"));
        var token = Xunit.TestContext.Current.CancellationToken;
        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.SubmitAsync(token)));
        Assert.Equal(["External"], context.GetValidationMessages());
        external.Clear();
        await cut.InvokeAsync(() => cut.Instance.SubmitAsync(token));
        Assert.Equal(1, submitted);
    }

    [Fact]
    public async Task SubmitAsync_CanceledPendingPass_AllowsRetryWithoutDuplicateCallbacks()
    {
        var context = new EditContext(new FormFlowModel());
        using var cancellation = new CancellationTokenSource();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = 0;
        var callbacks = 0;
        var cut = Render<OmniForm<FormFlowModel>>(p => p.Add(c => c.EditContext, context)
            .Add(c => c.ValidationAsyncWithCancellation, async (_, store, _) =>
            {
                if (++attempts != 1) return;
                entered.TrySetResult();
                await release.Task;
                store.Add(context.Field("Nome"), "Late");
            })
            .Add(c => c.OnValidSubmit, _ => callbacks++)
            .Add(c => c.OnInvalidSubmit, _ => callbacks++)
            .AddChildContent("body"));
        var token = Xunit.TestContext.Current.CancellationToken;
        var first = cut.InvokeAsync(() => cut.Instance.SubmitAsync(cancellation.Token));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
        await cut.InvokeAsync(() => cut.Instance.SubmitAsync(token));
        Assert.Equal(1, attempts);
        cancellation.Cancel();
        await cut.InvokeAsync(() => cut.Instance.SubmitAsync(token));
        release.SetResult();
        await first;
        Assert.Equal(2, attempts);
        Assert.Equal(1, callbacks);
        Assert.Empty(context.GetValidationMessages());
    }
}
