namespace Omni.Blazor.Tests.Components.Buttons;

public sealed class AsyncActivationTests : TestContextBase
{
    [Theory]
    [InlineData(nameof(OmniButton))]
    [InlineData(nameof(OmniSplitButton))]
    [InlineData(nameof(OmniMenuItem))]
    public async Task OnClick_ComandoPendente_IgnoraReentradaEAceitaNovaAcao(string component)
    {
        var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        Task Execute(MouseEventArgs args)
        {
            calls++;
            return calls == 1 ? pending.Task : Task.CompletedTask;
        }

        switch (component)
        {
            case nameof(OmniButton):
                await VerifyAsync(Render<OmniButton>(p => p.Add(c => c.OnClick, Execute)));
                break;
            case nameof(OmniSplitButton):
                await VerifyAsync(Render<OmniSplitButton>(p => p.Add(c => c.OnClick, Execute)));
                break;
            default:
                await VerifyAsync(Render<OmniMenuItem>(p => p.Add(c => c.OnClick, Execute)));
                break;
        }

        async Task VerifyAsync<T>(IRenderedComponent<T> view) where T : IComponent
        {
            var first = view.Find("button").ClickAsync(new());
            try
            {
                view.WaitForAssertion(() => Assert.Equal(1, calls));
                await view.Find("button").ClickAsync(new());
                Assert.Equal(1, calls);
                Assert.Equal("true", view.Find("button").GetAttribute("aria-busy"));
            }
            finally
            {
                pending.SetResult();
                await first;
            }

            await view.Find("button").ClickAsync(new());
            Assert.Equal(2, calls);
            Assert.NotEqual("true", view.Find("button").GetAttribute("aria-busy"));
        }
    }
}
