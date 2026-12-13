using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Buttons;

public sealed class ButtonActivationTests
{
    [Fact]
    public async Task Invoke_NestedFailure_RestoresOuterButton()
    {
        var args = new MouseEventArgs();
        var inner = EventCallback.Factory.Create<MouseEventArgs>(this, (Action<MouseEventArgs>)(_ =>
        {
            Assert.Equal("inner", ButtonActivation.Current?.Id);
            throw new InvalidOperationException();
        }));
        var outer = EventCallback.Factory.Create<MouseEventArgs>(this, async (MouseEventArgs _) =>
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                ButtonActivation.Invoke(new ElementReference("inner"), inner, args));
            Assert.Equal("outer", ButtonActivation.Current?.Id);
        });

        await ButtonActivation.Invoke(new ElementReference("outer"), outer, args);

        Assert.Null(ButtonActivation.Current);
    }

    [Fact]
    public async Task Invoke_PendingCallback_DoesNotLeakButtonIntoContinuation()
    {
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callback = EventCallback.Factory.Create<MouseEventArgs>(this, async (MouseEventArgs _) =>
        {
            Assert.Equal("sender", ButtonActivation.Current?.Id);
            await resume.Task;
            Assert.Null(ButtonActivation.Current);
        });

        var pending = ButtonActivation.Invoke(new ElementReference("sender"), callback, new MouseEventArgs());
        Assert.Null(ButtonActivation.Current);
        resume.SetResult();
        await pending;
    }
}
