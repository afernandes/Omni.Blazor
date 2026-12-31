using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class DialogWindowBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Move_WindowOV15_DragsResizesAndRestoresBounds()
    {
        await using var context = await fixture.CreateContextAsync(width: 1100, height: 900);
        var page = await OpenAsync(context);
        var modal = page.Locator(".omni-dialog");
        var move = modal.Locator("[data-dialog-move]");
        var size = modal.Locator("[data-dialog-resize]");
        var toggle = modal.Locator("[data-dialog-maximize]");
        await move.HoverAsync();
        var original = (await modal.BoundingBoxAsync())!;
        var grip = (await move.BoundingBoxAsync())!;
        await page.Mouse.MoveAsync(grip.X + 8, grip.Y + 8);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(grip.X + 48, grip.Y + 8, new() { Steps = 4 });
        await page.Mouse.UpAsync();
        var moved = (await modal.BoundingBoxAsync())!;
        Assert.InRange(moved.X - original.X, 38, 42);
        await move.PressAsync("ArrowLeft");
        await size.PressAsync("ArrowRight");
        var adjusted = (await modal.BoundingBoxAsync())!;
        Assert.InRange(moved.X - adjusted.X, 11, 13);
        Assert.InRange(adjusted.Width - moved.Width, 11, 13);

        await toggle.ClickAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.InRange((await modal.BoundingBoxAsync())!.Width, 1075, 1101);
        await toggle.PressAsync("Enter");
        await Expect(toggle).ToHaveAttributeAsync("aria-pressed", "false");
        var restored = (await modal.BoundingBoxAsync())!;
        Assert.InRange(Math.Abs(restored.Width - adjusted.Width), 0, 1);
        Assert.InRange(Math.Abs(restored.X - adjusted.X), 0, 1);
        await page.Mouse.ClickAsync(2, 2);
        await Expect(modal).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Resize_SoftwareKeyboardOV16_KeepsInputAndCloseWithinVisualViewport()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 360, height: 740);
        var page = await OpenAsync(context);
        var modal = page.Locator(".omni-dialog");
        await modal.Locator("[data-dialog-maximize]").TapAsync();
        await Expect(modal).ToHaveAttributeAsync("data-window-maximized", "");
        var input = modal.Locator("input:enabled:visible").Last;
        await input.FocusAsync();
        await page.SetViewportSizeAsync(320, 300);
        await page.WaitForFunctionAsync("""
            () => {
                const box = document.querySelector('.omni-dialog').getBoundingClientRect();
                const field = document.activeElement.getBoundingClientRect();
                return document.activeElement.tagName === 'INPUT' && box.right <= 321 && box.bottom <= 301 &&
                    field.top >= box.top && field.bottom <= box.bottom + 1;
            }
            """, null, new() { Timeout = 5000 });
        await modal.Locator(".omni-dialog-close").TapAsync();
        await Expect(modal).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Enter_HiddenActionsOV17_UsesOnlyAvailableDefaultsAndCancellation()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var hits = await page.EvaluateAsync<string[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const el = document.body.appendChild(document.createElement('div'));
                el.innerHTML = '<button class="omni-autofocus" hidden>Hidden</button><input>' +
                    '<button data-omni-default hidden>Invalid</button><button data-omni-default>OK</button>' +
                    '<button data-omni-cancel aria-disabled="true">Invalid</button><button data-omni-cancel>Cancel</button>';
                const hits = [];
                el.addEventListener('click', event => hits.push(event.target.textContent));
                invoke('setupOverlay', ['commands', el, null]);
                try {
                    for (const key of ['Enter', 'Escape'])
                        document.activeElement.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
                    return hits;
                } finally {
                    invoke('teardownOverlay', ['commands']);
                    el.remove();
                }
            }
            """);
        Assert.Equal(new[] { "OK", "Cancel" }, hits);
    }

    [Fact]
    public async Task Dispose_WindowOV18_AbortsViewportHandlersAndCancelsFrames()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var result = await page.EvaluateAsync<int[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const wrap = document.body.appendChild(document.createElement('div'));
                wrap.className = 'omni-dialog-wrap';
                wrap.innerHTML = '<div tabindex="-1"><div class="omni-dialog-head"><button data-dialog-maximize>Max</button></div></div>';
                const modal = wrap.firstElementChild;
                const button = modal.querySelector('button');
                let opened = 0;
                try {
                    for (let n = 0; n < 100; n++) {
                        invoke('setupOverlay', ['cycle', modal, false]);
                        if (document.activeElement === button) opened++;
                        window.dispatchEvent(new Event('resize'));
                        invoke('teardownOverlay', ['cycle']);
                    }
                    window.dispatchEvent(new Event('resize'));
                    button.click();
                    await new Promise(requestAnimationFrame);
                    return [opened, wrap.style.width ? 1 : 0, modal.hasAttribute('data-window-maximized') ? 1 : 0];
                } finally { wrap.remove(); }
            }
            """);
        Assert.Equal(new[] { 100, 0, 0 }, result);
    }

    [Fact]
    public async Task SetupOverlay_LateActivationOV17_PreservesEditingFocusAndSelection()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var preserved = await page.EvaluateAsync<bool>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const modal = document.body.appendChild(document.createElement('section'));
                modal.innerHTML = '<input><input value="draft">';
                const field = modal.lastElementChild;
                field.focus();
                field.setSelectionRange(1, 3);
                try {
                    invoke('setupOverlay', ['late-edit', modal, false]);
                    return document.activeElement === field && field.selectionStart === 1 && field.selectionEnd === 3;
                } finally {
                    invoke('teardownOverlay', ['late-edit']);
                    modal.remove();
                }
            }
            """);
        Assert.True(preserved);
    }

    [Fact]
    public async Task Open_UnobstructedViewportOV19_LeavesSizingToCss()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var result = await page.EvaluateAsync<bool>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const wrap = document.body.appendChild(document.createElement('div'));
                wrap.className = 'omni-dialog-wrap';
                wrap.innerHTML = '<div class="omni-dialog"><input></div>';
                const modal = wrap.firstElementChild;
                const observer = new MutationObserver(() => {});
                observer.observe(wrap, { attributeFilter: ['style'] });
                try {
                    invoke('setupOverlay', ['normal', modal, false]);
                    const focused = document.activeElement === modal.firstElementChild;
                    invoke('teardownOverlay', ['normal']);
                    return focused && observer.takeRecords().length === 0;
                } finally {
                    observer.disconnect();
                    wrap.remove();
                }
            }
            """);
        Assert.True(result);
    }

    [Fact]
    public async Task Move_RapidPointerEventsOV20_CoalescesAndFlushesFinalPosition()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var result = await page.EvaluateAsync<bool>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const wrap = document.body.appendChild(document.createElement('div'));
                wrap.className = 'omni-dialog-wrap';
                wrap.innerHTML = '<div class="omni-dialog" style="animation:none;width:340px"><div class="omni-dialog-head"><button data-dialog-move>Move</button></div></div>';
                const modal = wrap.firstElementChild;
                const head = modal.firstElementChild;
                head.setPointerCapture = () => {};
                const send = (type, x) => head.dispatchEvent(new PointerEvent(type, {
                    pointerId: 23, clientX: x, clientY: 10, bubbles: true, isPrimary: true
                }));
                try {
                    invoke('setupOverlay', ['move', modal, false]);
                    const start = modal.getBoundingClientRect().left;
                    send('pointerdown', 0);
                    for (let i = 1; i <= 100; i++) send('pointermove', i);
                    const deferred = !modal.hasAttribute('data-window-bounds');
                    await new Promise(requestAnimationFrame);
                    const last = Math.abs(modal.getBoundingClientRect().left - start - 100) <= 1;
                    send('pointermove', 110);
                    send('pointerup', 110);
                    return deferred && last && Math.abs(modal.getBoundingClientRect().left - start - 110) <= 1;
                } finally {
                    invoke('teardownOverlay', ['move']);
                    wrap.remove();
                }
            }
            """);
        Assert.True(result);
    }

    [Fact]
    public async Task Resize_StackedWindowsOV20_SharesListenersAndReleasesAfterLastClose()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var result = await page.EvaluateAsync<bool>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const original = window.addEventListener;
                const remove = window.removeEventListener;
                const live = new Set();
                let registrations = 0;
                window.addEventListener = function (name, listener, options) {
                    if (name === 'resize') {
                        registrations++;
                        live.add(listener);
                        options?.signal?.addEventListener('abort', () => live.delete(listener));
                    }
                    original.call(this, name, listener, options);
                };
                window.removeEventListener = function (name, listener, options) {
                    if (name === 'resize') live.delete(listener);
                    remove.call(this, name, listener, options);
                };
                const host = document.body.appendChild(document.createElement('div'));
                try {
                    for (const key of ['outer', 'child']) {
                        const wrap = host.appendChild(document.createElement('div'));
                        wrap.className = 'omni-dialog-wrap';
                        wrap.innerHTML = '<div tabindex="-1"><input></div>';
                        invoke('setupOverlay', [key, wrap.firstElementChild, false]);
                    }
                    invoke('teardownOverlay', ['outer']);
                    const retained = live.size === 1;
                    invoke('teardownOverlay', ['child']);
                    return registrations === 1 && retained && live.size === 0;
                } finally {
                    window.addEventListener = original;
                    window.removeEventListener = remove;
                    host.remove();
                }
            }
            """);
        Assert.True(result);
    }

    [Fact]
    public async Task Edit_HeldKeysOV21_CommitsOnceAndPreservesComposition()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var result = await page.EvaluateAsync<bool>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const host = document.body.appendChild(document.createElement('div'));
                host.innerHTML = '<input><button data-omni-default>Save</button><button data-omni-cancel>Cancel</button>';
                const hits = [];
                host.onclick = e => hits.push(e.target.textContent);
                invoke('setupOverlay', ['rapid', host, null]);
                try {
                    for (const key of ['Enter', 'Escape']) {
                        for (const extra of [{ isComposing: true }, {}, { repeat: true }])
                            host.firstChild.dispatchEvent(new KeyboardEvent('keydown', { key, ...extra, bubbles: true, cancelable: true }));
                    }
                    return hits.join(',') === 'Save,Cancel';
                } finally {
                    invoke('teardownOverlay', ['rapid']);
                    host.remove();
                }
            }
            """);
        Assert.True(result);
    }

    [Fact]
    public async Task Edit_FastFieldSwitchOV21_LeavesLatestTextAndCaretInPlace()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var fields = page.Locator(".omni-dialog input:enabled:visible");
        var name = fields.First;
        var email = page.Locator(".omni-dialog input[type=email]");
        await name.PressSequentiallyAsync("Ana");
        await email.FillAsync("ana@example.com");
        await name.PressAsync("End");
        await name.PressSequentiallyAsync(" Silva");
        await email.FillAsync("silva@example.com");
        await name.PressAsync("Home");
        await name.PressSequentiallyAsync("X");
        await Expect(name).ToHaveValueAsync("XAna Silva");
        await Expect(email).ToHaveValueAsync("silva@example.com");
        await Expect(name).ToBeFocusedAsync();
        Assert.Equal(1, await name.EvaluateAsync<int>("el => el.selectionStart"));
        await page.Keyboard.PressAsync("Escape");
        await Expect(page.Locator(".omni-dialog")).ToHaveCountAsync(0);
    }

    private async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Modal com formulário", Exact = true }).ClickAsync();
        await Expect(page.Locator(".omni-dialog")).ToBeVisibleAsync();
        await Expect(page.Locator(".omni-dialog input:enabled:visible").First).ToBeFocusedAsync();
        return page;
    }
}
