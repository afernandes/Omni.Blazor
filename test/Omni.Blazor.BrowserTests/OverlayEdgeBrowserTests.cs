using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class OverlayEdgeBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Focus_DisabledTooltipOV32_ClosesOnEscapeAndRecycling()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "tooltip");
        var anchor = page.Locator("[data-omni-tooltip-key=publish]");
        var tip = page.GetByRole(AriaRole.Tooltip);
        await anchor.EvaluateAsync("node => node.setAttribute('aria-describedby', 'existing')");
        await anchor.FocusAsync();
        await Expect(tip).ToContainTextAsync("Conclua a revisão");
        await Expect(tip).ToBeInViewportAsync(new() { Ratio = 0.99f });
        var id = await tip.GetAttributeAsync("id");
        Assert.False(string.IsNullOrWhiteSpace(id));
        await Expect(anchor).ToHaveAttributeAsync("aria-describedby", $"existing {id}");
        await page.Keyboard.PressAsync("Escape");
        await Expect(tip).ToHaveCountAsync(0);
        await Expect(anchor).ToHaveAttributeAsync("aria-describedby", "existing");
        await anchor.HoverAsync();
        await Expect(tip).ToBeVisibleAsync();
        await anchor.EvaluateAsync("node => node.dataset.omniTooltipKey = 'other'");
        await Expect(page.Locator(".omni-tooltip")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("ltr", "ArrowRight", "ArrowLeft")]
    [InlineData("rtl", "ArrowLeft", "ArrowRight")]
    public async Task Navigate_SubmenuOV34_FollowsReadingDirectionAndRestoresParent(string direction, string enter, string back)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "context-menu");
        await page.EvaluateAsync("dir => document.documentElement.dir = dir", direction);
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "Mais opções para Marina Costa" });
        await trigger.PressAsync("Enter");
        var branch = page.GetByRole(AriaRole.Menuitem, new() { Name = "Compartilhar" });
        var command = page.GetByRole(AriaRole.Menuitem, new() { Name = "Preparar e-mail" });
        await branch.FocusAsync();
        foreach (var key in new[] { back, "Escape" })
        {
            await branch.PressAsync(enter);
            await Expect(command).ToBeFocusedAsync();
            await page.Keyboard.PressAsync(key);
            await Expect(branch).ToBeFocusedAsync();
        }
        await branch.PressAsync("Enter");
        await Expect(command).ToBeFocusedAsync();
        await command.PressAsync("Enter");
        await Expect(page.Locator(".omni-toast-detail")).ToHaveTextAsync("marina@forno.com.br");
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Tap_NarrowSubmenuOV34_KeepsBackAndCommandReachable()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 320, height: 480);
        var page = await OpenAsync(context, "context-menu");
        await page.GetByRole(AriaRole.Button, new() { Name = "Mais opções para Marina Costa" }).TapAsync();
        var branch = page.GetByRole(AriaRole.Menuitem, new() { Name = "Compartilhar" });
        await branch.TapAsync();
        var menu = page.Locator(".omni-context-menu");
        await Expect(menu.Locator("[data-omni-back]")).ToBeInViewportAsync();
        await Expect(menu.GetByRole(AriaRole.Menuitem).Last).ToBeInViewportAsync();
        var audit = await menu.RunAxe();
        Assert.Empty(audit.Violations ?? []);
        await menu.Locator("[data-omni-back]").TapAsync();
        await Expect(branch).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(menu).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("dark", true)]
    [InlineData("light", false)]
    public async Task Render_OverlayMotionOV35_RespectsThemeAndMotionPreference(string theme, bool reduce)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "tooltip");
        await page.EmulateMediaAsync(new() { ReducedMotion = reduce ? ReducedMotion.Reduce : ReducedMotion.NoPreference });
        var styles = await page.EvaluateAsync<string[]>("""
            theme => {
                document.documentElement.dataset.theme = theme;
                return ['omni-tooltip', 'omni-popover', 'omni-context-menu'].map(name => {
                    const el = document.body.appendChild(document.createElement('div'));
                    el.className = name;
                    const css = getComputedStyle(el);
                    const value = css.animationName + '/' + css.transitionProperty;
                    el.remove();
                    return value;
                });
            }
            """, theme);
        Assert.All(styles, value => Assert.Equal(reduce ? "none/none" : "omni-fade-in/none", value));
        await page.Locator("[data-omni-tooltip-key=publish]").FocusAsync();
        var tooltip = page.GetByRole(AriaRole.Tooltip);
        await Expect(tooltip).ToBeVisibleAsync();
        var result = await tooltip.RunAxe();
        Assert.Empty(result.Violations ?? []);
    }

    [Fact]
    public async Task Escape_GrowingNestedPopoverOV33_ClosesOnlyFocusedLevel()
    {
        await using var context = await fixture.CreateContextAsync(width: 480, height: 600);
        var page = await OpenAsync(context, "popover");
        var outer = page.GetByRole(AriaRole.Button, new() { Name = "Consultar entrega" });
        var inner = page.GetByRole(AriaRole.Button, new() { Name = "Consultar itens" });
        await outer.ClickAsync();
        await inner.ClickAsync();
        var expand = page.GetByRole(AriaRole.Button, new() { Name = "Instruções de retirada" });
        await expand.PressAsync("Enter");
        var content = page.GetByText("Apresente o número do pedido", new() { Exact = false });
        await Expect(content).ToBeInViewportAsync(new() { Ratio = 0.99f });
        await expand.PressAsync("Escape");
        await Expect(inner).ToBeFocusedAsync();
        await Expect(expand).ToHaveCountAsync(0);
        await inner.PressAsync("Escape");
        await Expect(outer).ToBeFocusedAsync();
        await Expect(inner).ToHaveCountAsync(0);
    }

    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }
}
