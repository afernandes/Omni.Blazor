using System.Linq.Expressions;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Omni.Blazor.Tests.Components.Overlay;

public sealed class DialogValidationTests : TestContextBase
{
    public string? Choice { get; set; } = "A";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SubmitAsync_CloseOrChangeSelection_RejectsStaleValidation(bool close)
    {
        var service = Services.GetRequiredService<DialogService>();
        var host = Render<OmniDialogHost>();
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var accepted = new List<string?>();
        var context = new EditContext(this);
        Task Validate(EditContext editContext, ValidationMessageStore messages, CancellationToken token)
        {
            if (!started.TrySetResult(token)) return Task.CompletedTask;
            return release.Task;
        }

        RenderFragment selector = builder =>
        {
            builder.OpenComponent<OmniSelect<string>>(0);
            builder.AddAttribute(1, "Items", new[] { "A", "B" });
            builder.AddAttribute(2, "Value", Choice);
            builder.AddAttribute(3, "ValueExpression", (Expression<Func<string?>>)(() => Choice));
            builder.AddAttribute(4, "ValueChanged", EventCallback.Factory.Create<string?>(this, value => Choice = value));
            builder.CloseComponent();
        };
        var dialog = service.OpenAsync<OmniForm<DialogValidationTests>>("Escolha", new()
        {
            ["EditContext"] = context,
            ["ChildContent"] = selector,
            ["ValidationAsyncWithCancellation"] = (Func<EditContext, ValidationMessageStore, CancellationToken, Task>)Validate,
            ["OnValidSubmit"] = EventCallback.Factory.Create<EditContext>(this, _ => accepted.Add(Choice))
        });
        host.WaitForElement(".omni-select-trigger");
        var form = host.FindComponent<OmniForm<DialogValidationTests>>();
        var cancellation = Xunit.TestContext.Current.CancellationToken;
        var pending = form.InvokeAsync(() => form.Instance.SubmitAsync(cancellation));
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5), cancellation);
        if (close)
        {
            service.Close();
            host.WaitForAssertion(() => Assert.Empty(host.FindAll("[role=dialog]")));
        }
        else
        {
            host.Find(".omni-select-trigger").Click();
            host.FindAll(".omni-select-option")[1].Click();
            Assert.Equal("B", Choice);
        }

        var cancelled = token.IsCancellationRequested;
        release.SetResult();
        await pending;
        Assert.True(cancelled);
        Assert.Empty(accepted);
        if (!close)
        {
            await form.InvokeAsync(() => form.Instance.SubmitAsync(cancellation));
            Assert.Equal(["B"], accepted);
            service.Close();
        }
        await dialog.WaitAsync(TimeSpan.FromSeconds(5), cancellation);
    }
}
