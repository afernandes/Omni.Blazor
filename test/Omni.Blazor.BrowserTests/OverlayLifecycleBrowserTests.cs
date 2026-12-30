using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class OverlayLifecycleBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public Task Open_PortalMenuOV01_AbovePopoverAndBelowTooltip() =>
        VerifyAsync("""
            dialog.setAttribute('popover', 'manual');
            dialog.style.cssText = 'position:fixed;inset:0;width:100%;height:100%;margin:0';
            dialog.showPopover();
            open();
            await frame();
            const r = item.getBoundingClientRect();
            const hit = () => document.elementFromPoint(r.left + 3, r.top + 3);
            const above = item.contains(hit());
            const tip = host.appendChild(document.createElement('div'));
            tip.setAttribute('popover', 'manual');
            tip.style.cssText = 'position:fixed;inset:0;margin:0;width:100%;height:100%';
            invoke('showTooltip', [tip]);
            return [above, hit() === tip];
            """);

    [Fact]
    public Task Escape_PortalInsideModalOV02_DismissesOnlyMenu() =>
        VerifyAsync("""
            invoke('setupOverlay', ['ov-modal', dialog, { dotnet, method: 'parent' }]);
            invoke('registerClickOutside', ['owner', '#owner', dotnet, 'outside']);
            invoke('registerEsc', ['owner', dotnet, 'owner']);
            open();
            await frame();
            const focused = document.activeElement === item;
            item.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', isComposing: true, bubbles: true }));
            item.click();
            await new Promise(resolve => setTimeout(resolve, 0));
            item.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true }));
            const escaped = calls.join() === 'OnEsc';
            document.body.dispatchEvent(new MouseEvent('mousedown', { bubbles: true }));
            return [focused, escaped && calls.join() === 'OnEsc,OnClickOutside'];
            """);

    private async Task VerifyAsync(string scenario)
    {
        await using var context = await fixture.CreateContextAsync(width: 800, height: 600);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var results = await page.EvaluateAsync<bool[]>(Start + Environment.NewLine + scenario + Environment.NewLine + End);
        Assert.Equal(new[] { true, true }, results);
    }

    private const string Start = """
        async () => {
            const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
            const host = document.body.appendChild(document.createElement('div'));
            host.innerHTML = `
                <section tabindex="-1">
                    <button id="fallback">Back</button>
                    <div id="owner"><button aria-controls="ov-menu">Open</button></div>
                </section>
                <div id="ov-menu" class="omni-context-menu"><button role="menuitem">Choice</button></div>`;
            const dialog = host.firstElementChild;
            const trigger = dialog.querySelector('[aria-controls]');
            const menu = host.lastElementChild;
            const item = menu.firstElementChild;
            menu.style.cssText = 'width:180px;transition:none;animation:none;box-sizing:border-box';
            trigger.style.cssText = 'position:fixed;left:40px;top:40px;transition:none';
            const calls = [];
            const dotnet = { invokeMethodAsync: async method => calls.push(method) };
            const open = () => invoke('contextMenuOpen', [menu.id, menu, 0, 0, true, false, dotnet]);
            const frame = () => new Promise(requestAnimationFrame);
            try {
        """;

    private const string End = """
            } finally {
                invoke('contextMenuClose', [menu.id, false]);
                invoke('unregisterEsc', ['owner']);
                invoke('unregisterClickOutside', ['owner']);
                invoke('teardownOverlay', ['ov-modal']);
                host.remove();
            }
        }
        """;
}
