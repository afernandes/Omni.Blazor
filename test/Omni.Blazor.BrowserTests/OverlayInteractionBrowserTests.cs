using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class OverlayInteractionBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Escape_NestedPopoversInDialog_ClosesOnlyInnermostLayer()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var calls = await page.EvaluateAsync<string[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const host = document.createElement('div');
                host.innerHTML = '<section id="outer-panel"><div id="inner-panel"><button>Action</button></div></section>';
                document.body.append(host);
                const calls = [];
                const dotnet = { invokeMethodAsync: async name => { calls.push(name); } };
                const layers = ['outer-panel', 'inner-panel'];
                function release(id) {
                    invoke('unregisterEsc', [id]);
                    invoke('unregisterClickOutside', [id]);
                }
                try {
                    invoke('setupOverlay', ['modal', host, { dotnet, method: 'dialog' }]);
                    for (const id of layers) {
                        invoke('registerClickOutside', [id, '#' + id, dotnet]);
                        invoke('registerEsc', [id, dotnet, id]);
                    }
                    function escape() {
                        host.querySelector('button').dispatchEvent(new KeyboardEvent('keydown',
                            { key: 'Escape', cancelable: true, bubbles: true }));
                    }
                    escape();
                    release('inner-panel');
                    escape();
                    release('outer-panel');
                    escape();
                    return calls;
                } finally {
                    for (const id of layers) release(id);
                    invoke('teardownOverlay', ['modal']);
                    host.remove();
                }
            }
            """);
        Assert.Equal(new[] { "inner-panel", "outer-panel", "dialog" }, calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Dialog_StackedOverlays_RestoreSurvivingOpener(bool parentFirst)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var focus = await page.EvaluateAsync<string[]>("""
            async parentFirst => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const host = document.createElement('div');
                host.innerHTML = '<button id="opener">Open</button><div role="dialog"><input id="parent"></div>' +
                    '<div role="dialog"><input id="child"><button id="last">Done</button></div>';
                document.body.append(host);
                const [opener, parent, child] = host.children;
                const result = [];
                try {
                    opener.focus();
                    invoke('setupOverlay', ['first', parent]);
                    result.push(document.activeElement.id);
                    invoke('setupOverlay', ['second', child]);
                    result.push(document.activeElement.id);
                    child.lastChild.focus();
                    invoke('teardownOverlay', [parentFirst ? 'first' : 'second']);
                    (parentFirst ? parent : child).remove();
                    result.push(document.activeElement.id);
                    invoke('teardownOverlay', [parentFirst ? 'second' : 'first']);
                    result.push(document.activeElement.id);
                    return result;
                } finally {
                    invoke('teardownOverlay', ['second']);
                    invoke('teardownOverlay', ['first']);
                    host.remove();
                }
            }
            """, parentFirst);
        Assert.Equal(new[] { "parent", "child", parentFirst ? "last" : "parent", "opener" }, focus);
    }

    [Fact]
    public async Task Popover_EscapeInsidePanel_ReturnsToTrigger()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "Mais opções", Exact = true }).First;
        await trigger.ClickAsync();
        var panel = page.GetByRole(AriaRole.Dialog, new() { Name = "Mais opções" });
        await Expect(panel).ToBeVisibleAsync();
        var item = panel.Locator("button").First;
        await item.FocusAsync();
        await Expect(item).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(panel).ToBeHiddenAsync();
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Tooltip_NarrowViewportAfterScroll_RemainsVisibleAtEdge()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(360, 540);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tooltip");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var help = page.Locator(".omni-section-demo [aria-label=Ajuda]").First;
        await help.EvaluateAsync("e => e.scrollIntoView({block:'center'})");
        await help.HoverAsync();
        var tip = page.GetByRole(AriaRole.Tooltip);
        await Expect(tip).ToBeVisibleAsync();
        await Expect(tip).ToBeInViewportAsync(new() { Ratio = 0.99f });
    }
}
