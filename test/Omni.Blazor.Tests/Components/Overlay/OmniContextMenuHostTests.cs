using Microsoft.Extensions.DependencyInjection;
using Omni.Blazor.Services;

namespace Omni.Blazor.Tests.Components.Overlay;

/// <summary>
/// Behavioural contract for <see cref="OmniContextMenuHost"/>: empty until the
/// <c>ContextMenuService</c> opens with items, then renders an
/// <c>.omni-context-menu</c> wrapper hosting an <c>OmniMenu</c>.
/// </summary>
public class OmniContextMenuHostTests : TestContextBase
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnDismiss_MenuSubstituido_ExigeRevisaoAtual(bool restoreFocus)
    {
        var menu = Services.GetRequiredService<ContextMenuService>();
        var host = Render<OmniContextMenuHost>();
        await host.InvokeAsync(() => menu.Open(1, 2, [new ContextMenuItem { Text = "A" }]));
        int revision = menu.Revision;
        await host.InvokeAsync(() => menu.Open(3, 4, [new ContextMenuItem { Text = "B" }]));

        await host.InvokeAsync(() => host.Instance.OnDismiss(revision, restoreFocus));

        Assert.True(menu.IsOpen);
        Assert.Equal("B", host.Find(".omni-menu-item").TextContent.Trim());
        await host.InvokeAsync(() => host.Instance.OnDismiss(menu.Revision, restoreFocus));
        Assert.False(menu.IsOpen);
        Assert.Equal(restoreFocus, menu.RestoreFocusOnClose);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ActivateAsync_EventoAnterior_NaoExecutaComandoNemFechaMenuAtual(bool reabrir)
    {
        var menu = Services.GetRequiredService<ContextMenuService>();
        var host = Render<OmniContextMenuHost>();
        var chamadas = 0;
        var item = new ContextMenuItem
        {
            Text = "Excluir",
            OnClick = () =>
            {
                chamadas++;
                return Task.CompletedTask;
            }
        };
        await host.InvokeAsync(() => menu.Open(1, 2, [item]));
        var anterior = host.FindComponent<OmniMenuItem>().Instance.OnClick;
        if (reabrir)
            await host.InvokeAsync(() => menu.Open(3, 4, [item]));
        else
            await host.InvokeAsync(() => menu.Close());

        await host.InvokeAsync(() => anterior.InvokeAsync(new MouseEventArgs()));

        Assert.Equal(0, chamadas);
        Assert.Equal(reabrir, menu.IsOpen);
        if (reabrir)
        {
            await host.Find(".omni-menu-item").ClickAsync(new());
            Assert.Equal(1, chamadas);
            Assert.False(menu.IsOpen);
        }
    }

    [Fact]
    public async Task OnEsc_HostDescartado_NaoFechaMenuDeOutroHost()
    {
        var menu = Services.GetRequiredService<ContextMenuService>();
        var host = Render<OmniContextMenuHost>();
        await host.Instance.DisposeAsync();
        menu.Open(3, 4, [new ContextMenuItem { Text = "Atual" }]);

        host.Instance.OnEsc();

        Assert.True(menu.IsOpen);
        menu.Close();
    }

    [Fact]
    public async Task DisposeAsync_NeverOpened_SkipsJavaScriptCleanup()
    {
        var cut = Render<OmniContextMenuHost>();

        await cut.Instance.DisposeAsync();

        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public void Renders_nothing_when_closed()
    {
        var cut = Render<OmniContextMenuHost>();

        Assert.Empty(cut.FindAll(".omni-context-menu"));
    }

    [Fact]
    public async Task Renders_menu_when_service_opens()
    {
        var menu = Services.GetRequiredService<ContextMenuService>();
        var cut = Render<OmniContextMenuHost>();

        menu.Open(10, 20, new[]
        {
            new ContextMenuItem { Text = "Rename" },
            ContextMenuItem.Separator(),
            new ContextMenuItem { Text = "Delete", IsDanger = true }
        });
        await cut.InvokeAsync(() => { });

        Assert.NotNull(cut.Find(".omni-context-menu"));
        // Inner OmniMenu emits role="menu"
        Assert.NotNull(cut.Find(".omni-context-menu .omni-menu"));
        Assert.Equal("Rename", cut.Find(".omni-menu-item-label").TextContent.Trim());
    }

    [Fact]
    public async Task Propagates_disabled_state_to_menu_items()
    {
        var menu = Services.GetRequiredService<ContextMenuService>();
        var cut = Render<OmniContextMenuHost>();
        menu.Open(10, 20, new[] { new ContextMenuItem { Text = "Unavailable", Disabled = true } });
        await cut.InvokeAsync(() => { });

        Assert.True(cut.Find(".omni-menu-item").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Activate_NestedCommandsOV34_RejectsStaleCallbacksAndResetsOnReplace()
    {
        var service = Services.GetRequiredService<ContextMenuService>();
        var host = Render<OmniContextMenuHost>();
        var count = 0;
        Task CountAsync()
        {
            count++;
            return Task.CompletedTask;
        }

        var leaf = new ContextMenuItem { Text = "Run", OnClick = CountAsync };
        var branch = new ContextMenuItem { Text = "More", Children = [leaf], OnClick = CountAsync };
        await host.InvokeAsync(() => service.Open(5, 5, [branch]));
        host.Find("[aria-haspopup=menu]").Click();
        var stale = host.FindComponents<OmniMenuItem>().Last().Instance.OnClick;
        host.Find("[data-omni-back]").Click();
        await host.InvokeAsync(() => stale.InvokeAsync(new()));
        Assert.True(service.IsOpen);
        Assert.Equal(0, count);
        host.Find("[aria-haspopup=menu]").Click();
        await host.InvokeAsync(() => service.Open(10, 20, [leaf]));
        Assert.Empty(host.FindAll("[data-omni-back]"));
        host.Find("[role=menuitem]").Click();
        Assert.Equal(1, count);
        Assert.False(service.IsOpen);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LoadChildrenAsync_BackOrReplacement_CancelsAndDiscardsStaleCommands(bool replace)
    {
        var gate = new TaskCompletionSource<IReadOnlyList<ContextMenuItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var menu = Services.GetRequiredService<ContextMenuService>();
        var host = Render<OmniContextMenuHost>();
        CancellationToken pending = default;
        var item = new ContextMenuItem
        {
            Text = "More",
            LoadChildrenAsync = token =>
            {
                pending = token;
                return gate.Task;
            }
        };
        await host.InvokeAsync(() => menu.Open(1, 2, [item]));
        var loading = host.Find("[aria-haspopup=menu]").ClickAsync(new());
        host.WaitForAssertion(() => Assert.True(pending.CanBeCanceled));
        if (replace) await host.InvokeAsync(() => menu.Open(1, 2, [new ContextMenuItem { Text = "New" }]));
        else host.Find("[data-omni-back]").Click();
        gate.SetResult([new ContextMenuItem { Text = "Stale" }]);
        await loading;
        Assert.True(pending.IsCancellationRequested);
        Assert.Equal(replace ? "New" : "More", host.Find(".omni-menu-item-label").TextContent.Trim());
        Assert.DoesNotContain("Stale", host.Markup);
    }

    [Fact]
    public async Task LoadChildrenAsync_FailedRequest_ShowsRecoverableError()
    {
        var menu = Services.GetRequiredService<ContextMenuService>();
        var host = Render<OmniContextMenuHost>();
        var branch = new ContextMenuItem
        {
            Text = "Recent",
            LoadChildrenAsync = _ => throw new InvalidOperationException("Private details")
        };
        await host.InvokeAsync(() => menu.Open(1, 2, [branch]));
        host.Find("[aria-haspopup=menu]").Click();
        Assert.NotEmpty(host.Find("[role=status]").TextContent);
        Assert.DoesNotContain("Private details", host.Markup);
        host.Find("[data-omni-back]").Click();
        Assert.Empty(host.FindAll("[role=status]"));
    }

    [Fact]
    public async Task LoadChildrenAsync_DisposeWhileLoading_CancelsPendingOperation()
    {
        var menu = Services.GetRequiredService<ContextMenuService>();
        var host = Render<OmniContextMenuHost>();
        var gate = new TaskCompletionSource<IReadOnlyList<ContextMenuItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken pending = default;
        var item = new ContextMenuItem
        {
            Text = "Recent",
            LoadChildrenAsync = token =>
            {
                pending = token;
                return gate.Task;
            }
        };
        await host.InvokeAsync(() => menu.Open(1, 2, [item]));
        var loading = host.Find("[aria-haspopup=menu]").ClickAsync(new());
        host.WaitForAssertion(() => Assert.True(pending.CanBeCanceled));
        await host.InvokeAsync(async () => await host.Instance.DisposeAsync());
        gate.SetResult([new ContextMenuItem { Text = "Late" }]);
        await loading;
        Assert.True(pending.IsCancellationRequested);
        Assert.DoesNotContain("Late", host.Markup);
    }
}
