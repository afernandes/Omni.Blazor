using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class OptionPanelRegistrationTests
{
    [Fact]
    public async Task AttachAsync_ClosedDuringImport_ReleasesLateHandleOnce()
    {
        var runtime = new PendingDisplayRuntime("mountOptionPanel");
        var panel = new OptionPanelRegistration();
        var attaching = panel.AttachAsync(new TestJsModule(runtime), default);
        Assert.Equal(1, runtime.Requests);
        await panel.DisposeAsync();
        var handle = new TrackedJsHandle();
        runtime.Pending.SetResult(handle);
        await attaching;
        await panel.DisposeAsync();
        Assert.Equal(["dispose", "DisposeAsync"], handle.Calls);
    }
}
