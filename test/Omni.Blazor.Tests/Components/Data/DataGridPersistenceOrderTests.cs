using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public class DataGridPersistenceOrderTests : TestContextBase
{
    [Theory]
    [InlineData("update")]
    [InlineData("reset")]
    [InlineData("key")]
    [InlineData("dispose")]
    public async Task ApplyViewStateAsync_EarlierCallbackFinishesLast_PersistsLatestIntent(string intent)
    {
        var blocked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = RenderGrid(async state =>
        {
            if (state.Search != "one") return;
            entered.TrySetResult();
            await blocked.Task.WaitAsync(Xunit.TestContext.Current.CancellationToken);
        });
        var initial = cut.Instance.CaptureViewState();
        var first = cut.InvokeAsync(() => cut.Instance.ApplyViewStateAsync(initial with { Search = "one" }));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(3), Xunit.TestContext.Current.CancellationToken);
        switch (intent)
        {
            case "update":
                await cut.InvokeAsync(() => cut.Instance.ApplyViewStateAsync(initial with { Search = "two" }));
                break;
            case "reset":
                await cut.InvokeAsync(() => cut.Instance.ResetViewStateAsync());
                break;
            case "key":
                cut.Render(p => p.Add(c => c.PersistKey, "other"));
                break;
            case "dispose":
                cut.Instance.Dispose();
                break;
        }
        blocked.TrySetResult();
        await first;

        var writes = JSInterop.Invocations.Where(i => i.Identifier == "omniBlazor.storageSet").ToArray();
        if (intent != "update")
        {
            Assert.Empty(writes);
            if (intent == "reset") JSInterop.VerifyInvoke("omniBlazor.storageRemove");
            return;
        }
        Assert.Equal("two", cut.Instance.CaptureViewState().Search);
        Assert.NotEmpty(writes);
        using var json = System.Text.Json.JsonDocument.Parse((string)writes.Last().Arguments[1]!);
        Assert.Equal("two", json.RootElement.GetProperty("search").GetString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ResetViewStateAsync_SaveInFlight_RemovesAfterSave(bool saved)
    {
        using var save = new PendingGridSaveHandler();
        JSInterop.AddInvocationHandler(save);
        JSInterop.Setup<bool>("omniBlazor.storageRemove", "omni.grid.sample").SetResult(true);
        var cut = RenderGrid(_ => Task.CompletedTask);
        var initial = cut.Instance.CaptureViewState();
        var state = initial with { Search = "one" };
        var cancellation = Xunit.TestContext.Current.CancellationToken;
        var timeout = TimeSpan.FromSeconds(5);
        var write = cut.InvokeAsync(() => cut.Instance.ApplyViewStateAsync(state));
        Task reset;
        try
        {
            await save.Started.WaitAsync(timeout, cancellation);
            reset = cut.InvokeAsync(() => cut.Instance.ResetViewStateAsync());
            await cut.InvokeAsync(() => Assert.Equal(initial.Search, cut.Instance.CaptureViewState().Search));
            Assert.False(write.IsCompleted);
            Assert.False(reset.IsCompleted);
            Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "omniBlazor.storageRemove");
        }
        finally
        {
            save.Complete(saved);
        }

        await Task.WhenAll(write, reset).WaitAsync(timeout, cancellation);
        JSInterop.VerifyInvoke("omniBlazor.storageSet");
        JSInterop.VerifyInvoke("omniBlazor.storageRemove");
    }

    private IRenderedComponent<OmniDataGrid<string>> RenderGrid(Func<DataGridViewState, Task> changed) =>
        Render<OmniDataGrid<string>>(p => p
            .Add(c => c.Data, new[] { "one", "two" })
            .Add(c => c.PersistKey, "sample")
            .Add(c => c.Columns, b =>
            {
                b.OpenComponent<OmniDataGridColumn<string>>(0);
                b.AddAttribute(1, "Title", "Length");
                b.AddAttribute(2, "Property", (Func<string, object?>)(s => s.Length));
                b.CloseComponent();
            })
            .Add(c => c.ViewStateChanged, EventCallback.Factory.Create(this, changed)));
}
