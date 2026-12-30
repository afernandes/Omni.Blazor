using Microsoft.Extensions.DependencyInjection;

namespace Omni.Blazor.Tests.Components.Overlay;

/// <summary>
/// Behavioural contract for <see cref="OmniDialogHost"/>: stays empty when no
/// dialog is open, renders an overlay/dialog wrap when <c>DialogService</c>
/// pushes a dialog reference.
/// </summary>
public class OmniDialogHostTests : TestContextBase
{
    [Fact]
    public async Task DisposeAsync_CancelamentoAoEsquecerFoco_LiberaCapturaPendente()
    {
        var pending = JSInterop.Setup<bool>("omniBlazor.captureOverlayFocus", _ => true);
        JSInterop.Setup<bool>("omniBlazor.forgetOverlayFocus", _ => true).SetException(new TaskCanceledException());
        var service = Services.GetRequiredService<DialogService>();
        var cut = Render<OmniDialogHost>();
        var dialog = service.OpenAsync<OmniMenuSeparator>("Teste");
        try
        {
            cut.WaitForAssertion(() => Assert.Single(pending.Invocations));
            await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
            JSInterop.VerifyInvoke("omniBlazor.forgetOverlayFocus", 1);
        }
        finally
        {
            pending.SetResult(true);
            service.Close();
            await dialog;
        }
    }

    [Fact]
    public async Task DisposeAsync_CancelamentoDuranteLimpeza_LiberaRecursosUmaVez()
    {
        JSInterop.Setup<bool>("omniBlazor.observeDialogActivation", _ => true).SetResult(true);
        JSInterop.Setup<bool>("omniBlazor.unobserveDialogActivation", _ => true).SetException(new TaskCanceledException());
        var service = Services.GetRequiredService<DialogService>();
        var dialog = service.OpenAsync<OmniMenuSeparator>("Teste");
        var cut = Render<OmniDialogHost>();

        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());
        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());

        JSInterop.VerifyInvoke("omniBlazor.teardownOverlay", 1);
        JSInterop.VerifyInvoke("omniBlazor.unlockScroll", 1);
        JSInterop.VerifyInvoke("omniBlazor.unobserveDialogActivation", 1);
        service.Close();
        await dialog;
    }

    [Theory]
    [InlineData(true, "[data-omni-default]")]
    [InlineData(true, "[data-omni-cancel]")]
    [InlineData(false, "[data-omni-default]")]
    public async Task Close_AcaoDePromptAnterior_PreservaResultadoDoPromptAtual(bool confirm, string selector)
    {
        var service = Services.GetRequiredService<DialogService>();
        var host = Render<OmniDialogHost>();
        Task first = confirm ? service.Confirm("Continuar?") : service.Alert("Aviso");
        var second = service.Confirm("Excluir?");
        host.WaitForAssertion(() => Assert.Equal(2, host.FindAll("[role=dialog]").Count));

        await host.FindAll("[role=dialog]")[0].QuerySelector(selector)!.ClickAsync(new());

        Assert.Equal(2, service.OpenDialogs.Count);
        await host.FindAll("[role=dialog]")[1].QuerySelector("[data-omni-cancel]")!.ClickAsync(new());
        Assert.False(await second.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken));
        await host.Find("[data-omni-default]").ClickAsync(new());
        await first.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Render_HostMontadoComDialogosAbertos_RespeitaOrdemDeAbertura()
    {
        var service = Services.GetRequiredService<DialogService>();
        _ = service.OpenAsync<OmniMenuSeparator>("Primeiro");
        _ = service.OpenSideAsync<OmniMenuSeparator>("Painel");
        _ = service.OpenAsync<OmniMenuSeparator>("Último");

        var host = Render<OmniDialogHost>();

        Assert.Equal(new[] { "Primeiro", "Painel", "Último" },
            host.FindAll("[role=dialog]").Select(element => element.GetAttribute("aria-label")));
        Assert.Equal(host.FindAll("[role=dialog]").Select(element => element.Id),
            JSInterop.Invocations.Where(call => call.Identifier == "omniBlazor.setupOverlay")
                .Select(call => (string?)call.Arguments[0]));
        service.Close();
        service.Close();
        service.Close();
    }

    [Fact]
    public async Task SetupAsync_AberturaConcorrente_NaoDesmontaCamadaMaisRecente()
    {
        var setup = JSInterop.Setup<bool>("omniBlazor.setupOverlay", _ => true);
        var service = Services.GetRequiredService<DialogService>();
        var host = Render<OmniDialogHost>();
        _ = service.OpenAsync<OmniMenuSeparator>("Primeiro");
        host.WaitForAssertion(() => Assert.Single(setup.Invocations));
        _ = service.OpenAsync<OmniMenuSeparator>("Segundo");
        host.WaitForAssertion(() => Assert.Equal(2, host.FindAll("[role=dialog]").Count));

        await host.InvokeAsync(() => setup.SetResult(true));
        host.WaitForAssertion(() => Assert.Equal(2, setup.Invocations.Count));
        await host.InvokeAsync(() => { });

        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "omniBlazor.teardownOverlay");
        service.Close();
        service.Close();
    }

    [Fact]
    public async Task OnOverlayEscape_EventoDuplicado_PreservaDialogoAnterior()
    {
        var service = Services.GetRequiredService<DialogService>();
        var host = Render<OmniDialogHost>();
        var first = service.OpenAsync<OmniMenuSeparator>("Primeiro");
        var second = service.OpenAsync<OmniMenuSeparator>("Segundo");
        var id = service.OpenDialogs[^1].Id;

        await host.InvokeAsync(() => host.Instance.OnOverlayEscape(id));
        await host.InvokeAsync(() => host.Instance.OnOverlayEscape(id));

        Assert.True(second.IsCompletedSuccessfully);
        Assert.False(first.IsCompleted);
        service.Close();
    }

    [Fact]
    public async Task OnEscape_ModalAbertoDepoisDoPainel_FechaSomenteModal()
    {
        var service = Services.GetRequiredService<DialogService>();
        var host = Render<OmniDialogHost>();
        var panel = service.OpenSideAsync<OmniMenuSeparator>("Painel");
        var modal = service.OpenAsync<OmniMenuSeparator>("Modal");

        await host.InvokeAsync(host.Instance.OnEscape);

        Assert.True(modal.IsCompletedSuccessfully);
        Assert.False(panel.IsCompleted);
        service.CloseSide();
    }

    [Fact]
    public async Task OnEscape_FechamentoBloqueado_MantemDialogo()
    {
        var service = Services.GetRequiredService<DialogService>();
        var host = Render<OmniDialogHost>();
        var modal = service.OpenAsync<OmniMenuSeparator>("Modal", options: new() { CloseDialogOnEsc = false });

        await host.InvokeAsync(host.Instance.OnEscape);

        Assert.False(modal.IsCompleted);
        service.Close();
    }

    [Theory]
    [InlineData(".omni-dialog-overlay")]
    [InlineData(".omni-dialog-close")]
    public async Task Close_CliqueEmCamadaAnterior_PreservaAmbasAsCamadas(string selector)
    {
        var service = Services.GetRequiredService<DialogService>();
        var host = Render<OmniDialogHost>();
        var first = service.OpenAsync<OmniMenuSeparator>("Primeiro");
        var second = service.OpenAsync<OmniMenuSeparator>("Segundo");
        host.WaitForAssertion(() => Assert.Equal(2, host.FindAll(selector).Count));

        await host.FindAll(selector)[0].ClickAsync(new());

        Assert.False(first.IsCompleted);
        Assert.False(second.IsCompleted);
        await host.FindAll(selector)[1].ClickAsync(new());
        Assert.True(second.IsCompletedSuccessfully);
        service.Close();
    }

    [Fact]
    public void OpenSideAsync_AberturaReentrante_ConcluiTodasAsTarefasSubstituidas()
    {
        var service = Services.GetRequiredService<DialogService>();
        var first = service.OpenSideAsync<OmniMenuSeparator>("Primeiro");
        Task<object?>? nested = null;
        void Replace()
        {
            service.OnChange -= Replace;
            nested = service.OpenSideAsync<OmniMenuSeparator>("Terceiro");
        }
        service.OnChange += Replace;

        var second = service.OpenSideAsync<OmniMenuSeparator>("Segundo");
        service.CloseSide();

        Assert.True(first.IsCompletedSuccessfully);
        Assert.True(second.IsCompletedSuccessfully);
        Assert.True(nested?.IsCompletedSuccessfully);
    }

    [Fact]
    public void Renders_nothing_when_no_open_dialogs()
    {
        var cut = Render<OmniDialogHost>();

        Assert.Empty(cut.FindAll(".omni-dialog-host"));
        Assert.Empty(cut.FindAll(".omni-dialog"));
    }

    [Fact]
    public async Task Renders_dialog_when_service_opens_one()
    {
        var dialog = Services.GetRequiredService<DialogService>();
        var cut = Render<OmniDialogHost>();

        _ = dialog.OpenAsync<OmniMenuSeparator>("Test", parameters: null);
        await cut.InvokeAsync(() => { /* let OnChange propagate */ });

        Assert.NotNull(cut.Find(".omni-dialog-host"));
        Assert.NotNull(cut.Find(".omni-dialog"));
    }

    [Fact]
    public async Task OpenSideAsync_CustomLayoutOV13_AppliesSizeStyleAndMask()
    {
        var service = Services.GetRequiredService<DialogService>();
        var result = service.OpenSideAsync<OmniMenuSeparator>("Side", options: new()
        {
            Width = "315px",
            Height = "80vh",
            Style = "padding:4px",
            ShowMask = false
        });
        var host = Render<OmniDialogHost>();

        Assert.Equal("width:315px;height:80vh;padding:4px", host.Find(".omni-side-dialog").GetAttribute("style"));
        Assert.Empty(host.FindAll(".omni-dialog-overlay"));
        service.CloseSide(42);
        Assert.Equal(42, await result);
    }

    [Fact]
    public async Task Confirm_CustomOptionsOV13_PreservesSettingsAndResult()
    {
        var service = Services.GetRequiredService<DialogService>();
        var result = service.Confirm("Continue?", new ConfirmOptions
        {
            Width = "340px",
            ShowClose = false,
            CloseDialogOnEsc = false,
            CssClass = "custom-prompt"
        });
        var host = Render<OmniDialogHost>();

        Assert.Equal("width:340px", host.Find(".custom-prompt").GetAttribute("style"));
        Assert.Empty(host.FindAll(".omni-dialog-close"));
        await host.InvokeAsync(host.Instance.OnEscape);
        Assert.False(result.IsCompleted);
        host.Find("[data-omni-default]").Click();
        Assert.True(await result);
    }

    [Fact]
    public async Task Close_PendingGuardOV14_IgnoresRepeatedEscapeAndStaleCompletion()
    {
        var service = Services.GetRequiredService<DialogService>();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        int attempts = 0;
        var first = service.OpenSideAsync<OmniMenuSeparator>("First", options: new()
        {
            CanClose = () =>
            {
                attempts++;
                return gate.Task;
            }
        });
        var host = Render<OmniDialogHost>();
        var closing = host.InvokeAsync(host.Instance.OnEscape);
        await host.InvokeAsync(host.Instance.OnEscape);
        var next = service.OpenSideAsync<OmniMenuSeparator>("Next");
        gate.SetResult(true);
        await closing;

        Assert.Equal(1, attempts);
        Assert.Null(await first);
        Assert.False(next.IsCompleted);
        service.CloseSide("next");
        Assert.Equal("next", await next);
    }

    [Fact]
    public async Task Confirm_VetoOV14_RetriesWithoutLosingResult()
    {
        var service = Services.GetRequiredService<DialogService>();
        int calls = 0;
        var result = service.Confirm("Continue?", new ConfirmOptions { CanClose = () => Task.FromResult(++calls > 1) });
        var host = Render<OmniDialogHost>();
        host.Find("[data-omni-cancel]").Click();
        Assert.False(result.IsCompleted);
        host.Find("[data-omni-default]").Click();
        Assert.True(await result);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Close_FailedGuardOV14_AllowsRetryAndIgnoresNestedOwner()
    {
        var service = Services.GetRequiredService<DialogService>();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        int attempts = 0;
        var result = service.OpenAsync<OmniMenuSeparator>("Parent", options: new()
        {
            CanClose = () => ++attempts == 1 ? Task.FromException<bool>(new InvalidOperationException()) : gate.Task
        });
        var owner = service.Topmost();
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RequestCloseAsync(owner));
        var pending = service.RequestCloseAsync(owner);
        var child = service.Confirm("Continue?");
        gate.SetResult(true);
        await pending;
        Assert.False(result.IsCompleted);
        Assert.False(child.IsCompleted);
        service.Close(false);
        Assert.False(await child);
        await service.RequestCloseAsync(owner, 123);
        Assert.Equal(123, await result);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 3)]
    public async Task Open_WindowToolsOV15_AreOptIn(bool enabled, int count)
    {
        var service = Services.GetRequiredService<DialogService>();
        var result = service.OpenAsync<OmniMenuSeparator>("Window", options: new()
        {
            Draggable = enabled,
            Resizable = enabled,
            Maximizable = enabled
        });
        var host = Render<OmniDialogHost>();
        var tools = host.FindAll(".omni-dialog-tool");
        Assert.Equal(count, tools.Count);
        Assert.All(tools, tool => Assert.False(string.IsNullOrWhiteSpace(tool.GetAttribute("aria-label"))));
        service.Close();
        await result;
    }

    [Fact]
    public async Task Open_UntitledOV17_ProvidesAccessibleFallbackAndFocusTarget()
    {
        var service = Services.GetRequiredService<DialogService>();
        var result = service.Alert("Information", title: null);
        var host = Render<OmniDialogHost>();
        var modal = host.Find("[role=dialog]");
        Assert.False(string.IsNullOrWhiteSpace(modal.GetAttribute("aria-label")));
        Assert.Equal("-1", modal.GetAttribute("tabindex"));
        service.Close();
        await result;
    }
}
