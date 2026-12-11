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
        queue.Enqueue(new("a", "Arquivo", (progress, _) => { progress.Report(new(5, 5)); return Task.CompletedTask; }));
        view.WaitForAssertion(() => Assert.Contains("Concluído", view.Markup));
        Assert.Contains("5 B", view.Markup);
        Assert.EndsWith("custom", view.Find("section").ClassName);
    }
}
