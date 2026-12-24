using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class ElementRegistrationTests
{
    [Theory]
    [InlineData("mountOptionPanel")]
    [InlineData("mountVirtualKeyboard")]
    public async Task AttachAsync_ClosedDuringImport_ReleasesLateHandleOnce(string operation)
    {
        var runtime = new PendingDisplayRuntime(operation);
        var panel = new ElementRegistration();
        var attaching = panel.AttachAsync(new TestJsModule(runtime), operation, default);
        Assert.Equal(1, runtime.Requests);
        await panel.DisposeAsync();
        var handle = new TrackedJsHandle();
        runtime.Pending.SetResult(handle);
        await attaching;
        await panel.DisposeAsync();
        Assert.Equal(["dispose", "DisposeAsync"], handle.Calls);
    }
}
