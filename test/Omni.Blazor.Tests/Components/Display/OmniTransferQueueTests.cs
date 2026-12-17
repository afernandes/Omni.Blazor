using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Omni.Blazor.Tests.Components.Display;

public sealed class OmniTransferQueueTests : TestContextBase
{
    [Fact]
    public async Task Render_FilaControlada_ExibeConclusaoEAtributos()
    {
        await using var queue = new TransferQueueController();
        var view = Render<OmniTransferQueue>(p => p.Add(x => x.Controller, queue).Add(x => x.Class, "custom")
            .Add(x => x.Style, "margin:1px").AddUnmatched("data-test", "queue"));
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.Enqueue(new("a", "Arquivo", async (progress, token) =>
        {
            progress.Report(new(2, 5));
            await release.Task.WaitAsync(token);
            progress.Report(new(5, 5));
        }));
        try
        {
            await view.WaitForAssertionAsync(() =>
            {
                Assert.Contains("2 B", view.Markup);
                Assert.DoesNotContain("Concluído", view.Markup);
            }, TimeSpan.FromSeconds(5));
        }
        finally
        {
            release.TrySetResult();
        }
        await view.WaitForAssertionAsync(() =>
        {
            Assert.Contains("Concluído", view.Markup);
            Assert.Contains("5 B", view.Markup);
        }, TimeSpan.FromSeconds(5));
        Assert.EndsWith("custom", view.Find("section").ClassName);
    }
}
