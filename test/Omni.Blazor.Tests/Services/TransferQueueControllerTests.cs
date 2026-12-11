using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Omni.Blazor.Tests.Services;

public sealed class TransferQueueControllerTests
{
    [Fact]
    public async Task DisposeAsync_CallbackDeCancelamentoFalha_AguardaProviderELiberaItens()
    {
        var queue = new TransferQueueController();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.Enqueue(new("1", "Arquivo", async (_, token) =>
        {
            using var registration = token.Register(() => throw new InvalidOperationException("callback"));
            started.SetResult();
            await release.Task;
        }));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        var disposal = queue.DisposeAsync().AsTask();
        Assert.False(disposal.IsCompleted);
        release.SetResult();
        await Assert.ThrowsAsync<AggregateException>(() => disposal);
        Assert.Empty(queue.Items);
        Assert.Same(disposal, queue.DisposeAsync().AsTask());
    }

    [Fact]
    public async Task Enqueue_ConcorrenciaLimitada_MantemExcedenteNaFila()
    {
        await using var queue = new TransferQueueController(capacity: 3, concurrency: 1);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.Enqueue(new("1", "Primeiro", async (_, token) => { started.SetResult(); await Task.Delay(Timeout.InfiniteTimeSpan, token); }));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        queue.Enqueue(new("2", "Segundo", (_, _) => Task.CompletedTask));
        Assert.Equal(TransferState.Queued, queue.Items.Single(x => x.Id == "2").State);
        queue.Cancel("1");
        await queue.DisposeAsync();
        Assert.Empty(queue.Items);
    }

    [Fact]
    public async Task Retry_OperacaoFalha_ReexecutaComNovoEstado()
    {
        await using var queue = new TransferQueueController();
        var failed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.Changed += () =>
        {
            if (queue.Items.Any(x => x.CanRetry)) failed.TrySetResult();
            if (queue.Items.Any(x => x.State == TransferState.Completed)) completed.TrySetResult();
        };
        int attempts = 0;
        queue.Enqueue(new("1", "Arquivo", (_, _) => ++attempts == 1 ? Task.FromException(new IOException("temporary")) : Task.CompletedTask));
        await failed.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        Assert.True(queue.Retry("1"));
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(2, attempts);
        Assert.Null(queue.Items.Single().Failure);
    }

    [Fact]
    public async Task Enqueue_CapacidadeCompleta_RejeitaSemPerderItens()
    {
        await using var queue = new TransferQueueController(capacity: 1);
        queue.Enqueue(new("1", "Arquivo", (_, _) => Task.CompletedTask));
        Assert.Throws<InvalidOperationException>(() => queue.Enqueue(new("2", "Outro", (_, _) => Task.CompletedTask)));
        Assert.Single(queue.Items);
    }
}
