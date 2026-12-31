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
            await frame();
            const r = item.getBoundingClientRect();
            const hit = () => document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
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

    [Fact]
    public Task Resize_ZoomedContextMenuOV03_TracksAnchorAndClampsToViewport() =>
        VerifyAsync("""
            host.style.zoom = '1.25';
            menu.style.width = '1400px';
            menu.style.height = '1100px';
            open();
            const inside = () => {
                const r = menu.getBoundingClientRect();
                return r.left >= 0 && r.top >= 0 && r.right <= innerWidth + 1 && r.bottom <= innerHeight + 1;
            };
            const fits = inside();
            menu.style.width = '180px';
            menu.style.height = '80px';
            trigger.style.left = '180px';
            window.dispatchEvent(new Event('scroll'));
            await frame();
            await frame();
            const target = trigger.getBoundingClientRect();
            const r = menu.getBoundingClientRect();
            const aligned = inside() && Math.abs(r.left - target.left) < 2 && Math.abs(r.top - target.bottom - 4) < 2;
            invoke('contextMenuOpen', [menu.id, menu, innerWidth - 1, innerHeight - 1, false, false, dotnet]);
            await frame();
            await frame();
            return [fits && inside(), aligned];
            """);

    [Fact]
    public Task Close_DisabledOpenerOV04_RestoresFocusInsideParent() =>
        VerifyAsync("""
            invoke('setupOverlay', ['ov-modal', dialog, { dotnet }]);
            const child = host.appendChild(document.createElement('div'));
            child.innerHTML = '<button>Confirm</button>';
            let entered = 0, returned = 0;
            for (const reason of ['disabled', 'inert', 'removed']) {
                trigger.focus();
                invoke('setupOverlay', ['ov-child', child, { dotnet }]);
                if (child.contains(document.activeElement)) entered++;
                if (reason === 'removed') trigger.remove();
                else trigger.setAttribute(reason, '');
                invoke('teardownOverlay', ['ov-child']);
                if (document.activeElement === dialog.firstElementChild) returned++;
                trigger.removeAttribute(reason);
            }
            return [entered === 3, returned === 3];
            """);

    [Fact]
    public Task Dispose_NavigationOV05_ReleasesOrphanedPanelsAndCallbacks() =>
        VerifyAsync("""
            const original = window.ResizeObserver;
            const live = new Set();
            window.ResizeObserver = class extends original {
                observe(el, options) {
                    if (el.dataset.track) live.add(el);
                    super.observe(el, options);
                }
                unobserve(el) { live.delete(el); super.unobserve(el); }
            };
            try {
                for (let n = 0; n < 100; n++) {
                    const anchor = host.appendChild(document.createElement('div'));
                    anchor.dataset.track = 'yes';
                    const panel = anchor.appendChild(document.createElement('div'));
                    panel.setAttribute('popover', 'manual');
                    if (n % 4 === 3) {
                        panel.className = 'omni-datepicker-popover';
                        invoke('mountCalendar', ['calendar-' + n, anchor, dotnet, n, 4]);
                    } else invoke('floatingPopoverOpen', [anchor, panel, 4]);
                    if (n % 2 === 0) invoke('floatingPopoverClose', [panel]);
                    anchor.remove();
                }
                const pending = live.size;
                open();
                menu.remove();
                await frame();
                document.body.dispatchEvent(new MouseEvent('mousedown', { bubbles: true }));
                invoke('contextMenuClose', [menu.id, true]);
                return [pending === 50 && live.size === 0, calls.length === 0 && document.activeElement === trigger];
            } finally { window.ResizeObserver = original; }
            """);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Escape_ShowcaseActionsOV06_RestoresTheInvokingButton(bool keyboard)
    {
        await using var context = await fixture.CreateContextAsync(width: 800, height: 600);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/context-menu");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "Mais opções para Marina Costa" });
        await trigger.ScrollIntoViewIfNeededAsync();
        if (keyboard) await trigger.PressAsync("Enter");
        else await trigger.ClickAsync();

        var menu = page.Locator(".omni-context-menu:popover-open");
        var items = menu.GetByRole(AriaRole.Menuitem);
        await Assertions.Expect(items.First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("End");
        await Assertions.Expect(items.Last).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(menu).ToHaveCountAsync(0);
        await Assertions.Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public Task Open_MenuOV06_TransfersFocusBeforeImmediateKeyboardNavigation() =>
        VerifyAsync("""
            menu.style.visibility = 'hidden';
            trigger.focus();
            await frame();
            await frame();
            open();
            const transferred = document.activeElement === item;
            document.activeElement.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
            return [transferred, calls.join() === 'OnEsc'];
            """);

    [Fact]
    public async Task Tab_PersistentDrawerOV06_MainFitsAndScrollsByKeyboard()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 360, height: 540);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/wireframes/appbar-left-drawer-persistent");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var main = page.Locator("#main");
        await Assertions.Expect(main).ToHaveAttributeAsync("tabindex", "0");
        Assert.True(await main.EvaluateAsync<bool>("el => el.scrollWidth <= el.clientWidth + 1"));
        await main.FocusAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(main).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("PageDown");
        await page.WaitForFunctionAsync("() => document.querySelector('#main').scrollTop > 0");
    }

    [Fact]
    public Task Open_AnchoredOV08_ReadsMenuOnceAndStopsAtFirstAvailableItem() =>
        VerifyAsync("""
            menu.prepend(document.createElement('button'));
            menu.firstElementChild.setAttribute('role', 'menuitem');
            menu.firstElementChild.hidden = true;
            const extra = menu.appendChild(item.cloneNode(true));
            let reads = 0, scans = 0;
            const bounds = menu.getBoundingClientRect.bind(menu);
            menu.getBoundingClientRect = () => { reads++; return bounds(); };
            extra.getClientRects = () => { scans++; return []; };
            open();
            return [reads === 1, scans === 0 && document.activeElement === item];
            """);

    [Fact]
    public Task Scroll_StableMenuOV09_SkipsStyleChurnAndRespondsToZoom() =>
        VerifyAsync("""
            open();
            for (let i = 0; i < 4; i++) await frame();
            const observer = new MutationObserver(() => changes++);
            let changes = 0;
            observer.observe(menu, { attributes: true, attributeFilter: ['style'] });
            for (let i = 0; i < 100; i++) window.dispatchEvent(new Event('scroll'));
            await frame();
            await frame();
            observer.disconnect();
            host.style.zoom = '1.25';
            trigger.style.left = '160px';
            window.dispatchEvent(new Event('resize'));
            await frame();
            await frame();
            return [changes === 0, Math.abs(menu.getBoundingClientRect().left - trigger.getBoundingClientRect().left) <= 1];
            """);

    [Fact]
    public Task Observe_SharedAnchorOV10_SurvivesPartialCloseAndReleasesLastTarget() =>
        VerifyAsync("""
            const original = window.ResizeObserver;
            const active = new Set();
            let created = 0;
            window.ResizeObserver = class extends original {
                constructor(callback) { super(callback); created++; }
                observe(target) { active.add(target); super.observe(target); }
                unobserve(target) { active.delete(target); super.unobserve(target); }
                disconnect() { active.clear(); super.disconnect(); }
            };
            const panel = host.appendChild(document.createElement('div'));
            panel.setAttribute('popover', 'manual');
            try {
                open();
                invoke('floatingPopoverOpen', [trigger, panel, 4]);
                invoke('contextMenuClose', [menu.id, false]);
                const retained = active.has(trigger) && active.has(panel) && !active.has(menu);
                trigger.style.width = '250px';
                await frame();
                await frame();
                invoke('floatingPopoverClose', [panel]);
                return [created === 1 && retained, active.size === 0];
            } finally {
                invoke('floatingPopoverClose', [panel]);
                window.ResizeObserver = original;
            }
            """);

    [Fact]
    public Task Open_InitialZoomOV10_AppliesBoundsBeforeNativePromotion() =>
        VerifyAsync("""
            host.style.zoom = '1.25';
            let constrained = false;
            const show = menu.showPopover.bind(menu);
            menu.showPopover = () => {
                constrained = parseFloat(menu.style.maxWidth) > 0;
                show();
            };
            open();
            return [constrained, Math.abs(menu.getBoundingClientRect().left - trigger.getBoundingClientRect().left) <= 1];
            """);

    [Fact]
    public Task Resize_ScrollAndContentChangeOV12_RemeasuresOnceAndCancelsPendingFrame() =>
        VerifyAsync("""
            open();
            for (let i = 0; i < 4; i++) await frame();
            item.textContent = 'Updated';
            let reads = 0;
            const bounds = menu.getBoundingClientRect.bind(menu);
            menu.getBoundingClientRect = () => { reads++; return bounds(); };
            for (let i = 0; i < 50; i++) {
                window.dispatchEvent(new Event('scroll'));
                window.dispatchEvent(new Event('resize'));
            }
            await frame();
            const single = reads === 1;
            window.dispatchEvent(new Event('resize'));
            invoke('contextMenuClose', [menu.id, false]);
            await frame();
            return [single, reads === 1 && !menu.hasAttribute('popover')];
            """);

    [Fact]
    public Task Open_BottomRightTooltipOV31_AvoidsPointerAtZoom() =>
        VerifyAsync("""
            host.style.zoom = '1.25';
            const tip = host.appendChild(document.createElement('div'));
            tip.className = 'omni-tooltip';
            tip.setAttribute('popover', 'manual');
            tip.style.cssText = '--omni-tip-x:780px;--omni-tip-y:590px';
            tip.textContent = 'Delivery details '.repeat(5);
            invoke('showTooltip', [tip, 780, 580]);
            await frame();
            const r = tip.getBoundingClientRect();
            return [r.right <= 793 && r.left >= 7, r.bottom <= 575 && r.top >= 7];
            """);

    [Fact]
    public Task Recycle_DisabledAnchorOV32_DismissesOnlyItsTooltip() =>
        VerifyAsync("""
            trigger.disabled = true;
            trigger.dataset.omniTooltipKey = 'row1';
            const tip = host.appendChild(document.createElement('div'));
            tip.className = 'omni-tooltip';
            tip.setAttribute('popover', 'manual');
            tip.textContent = 'Unavailable';
            invoke('showTooltip', [tip, 0, 0, trigger, dotnet, 42]);
            await frame();
            const visible = tip.matches(':popover-open') && tip.getBoundingClientRect().top >= trigger.getBoundingClientRect().bottom;
            trigger.dataset.omniTooltipKey = 'row2';
            await frame();
            return [visible, !tip.matches(':popover-open') && calls.join() === 'OnAnchorLost'];
            """);

    [Fact]
    public Task Resize_AsyncNestedPanelOV33_RepositionsWithoutWindowEvent() =>
        VerifyAsync("""
            const wrap = dialog.appendChild(document.createElement('span'));
            wrap.style.cssText = 'position:fixed;left:300px;top:410px;width:80px;height:32px;zoom:1.2';
            wrap.innerHTML = '<div class="omni-popover omni-popover-bottom" style="animation:none;transition:none;width:160px">Info</div>';
            const panel = wrap.firstElementChild;
            invoke('popoverRegister', [wrap]);
            try {
                invoke('popoverAutoFlip', [wrap]);
                await new Promise(resolve => setTimeout(resolve, 150));
                panel.innerHTML = '<div style="height:260px">Loaded</div>';
                for (let i = 0; i < 50 && panel.getBoundingClientRect().bottom > 593; i++) await frame();
                const r = panel.getBoundingClientRect();
                return [r.bottom <= 593, r.top >= 7 && panel.classList.contains('omni-popover-top')];
            } finally { invoke('popoverUnregister', [wrap]); }
            """);

    [Fact]
    public Task Escape_ClosedNestedTriggerOV33_IgnoresLateRegistration() =>
        VerifyAsync("""
            const outer = dialog.appendChild(document.createElement('div'));
            outer.className = 'omni-popover-wrap omni-popover-open';
            outer.dataset.omniPpid = 'parent';
            outer.innerHTML = '<div class="omni-popover"><span data-omni-ppid="child" class="omni-popover-wrap"><button>Child</button></span></div>';
            try {
                for (const key of ['parent', 'child']) {
                    invoke('registerClickOutside', [key, '[data-omni-ppid="' + key + '"]', dotnet, 'outside']);
                    invoke('registerEsc', [key, dotnet, key]);
                }
                const key = new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true });
                outer.querySelector('button').dispatchEvent(key);
                return [key.defaultPrevented, calls.join() === 'parent'];
            } finally {
                for (const key of ['parent', 'child']) {
                    invoke('unregisterEsc', [key]);
                    invoke('unregisterClickOutside', [key]);
                }
            }
            """);

    [Fact]
    public Task Escape_AnchoredHintOV37_DismissesHintBeforeOwner() =>
        VerifyAsync("""
            invoke('registerClickOutside', ['owner', '#owner', dotnet, 'outside']);
            invoke('registerEsc', ['owner', dotnet, 'owner']);
            const tip = host.appendChild(document.createElement('div'));
            tip.setAttribute('popover', 'manual');
            tip.id = 'nested-hint';
            trigger.focus();
            invoke('showTooltip', [tip, 0, 0, trigger, dotnet, 7]);
            const escape = repeat => trigger.dispatchEvent(new KeyboardEvent('keydown',
                { key: 'Escape', bubbles: true, cancelable: true, repeat }));
            escape(false);
            const first = !tip.matches(':popover-open') && calls.join() === 'OnAnchorLost';
            escape(true);
            escape(false);
            return [first, calls.join() === 'OnAnchorLost,owner' && document.activeElement === trigger];
            """);

    [Fact]
    public Task Rotate_SoftKeyboardOV38_ConstrainsOpenMenuUntilClosed() =>
        VerifyAsync("""
            const view = window.visualViewport;
            const dimensions = { width: 330, height: 240, offsetLeft: 21, offsetTop: 32 };
            menu.style.cssText = 'width:700px;height:700px;transition:none;animation:none';
            open();
            for (let i = 0; i < 6; i++) await frame();
            try {
                for (const key of Object.keys(dimensions))
                    Object.defineProperty(view, key, { configurable: true, get: () => dimensions[key] });
                const orientation = screen.orientation ?? window;
                orientation.dispatchEvent(new Event(screen.orientation ? 'change' : 'orientationchange'));
                await frame();
                const constrained = () => {
                    const rect = menu.getBoundingClientRect();
                    return rect.left >= 20 && rect.top >= 31 && rect.right <= dimensions.width + 21 &&
                        rect.bottom <= dimensions.height + 32;
                };
                const portrait = constrained();
                dimensions.width = 440;
                dimensions.height = 156;
                view.dispatchEvent(new Event('resize'));
                await frame();
                return [portrait, constrained() && document.activeElement === item];
            } finally {
                for (const key of Object.keys(dimensions)) delete view[key];
            }
            """);

    [Fact]
    public Task Navigate_SubmenuLabelsOV39_SkipsUnavailableAndMatchesAccents() =>
        VerifyAsync("""
            item.textContent = 'Voltar';
            item.dataset.omniBack = 'true';
            menu.insertAdjacentHTML('beforeend', '<button role="menuitem" disabled>Abrir</button>' +
                '<button role="menuitem" aria-label="Árvore">One</button><button role="menuitem">Arquivo</button>');
            open();
            const press = (key, options = {}) => document.activeElement.dispatchEvent(
                new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, ...options }));
            press('a', { ctrlKey: true });
            const guarded = document.activeElement === item;
            press('a');
            const first = document.activeElement === menu.children[2];
            press('a');
            const second = document.activeElement === menu.lastElementChild;
            press('r');
            press('v');
            return [guarded && first && second, document.activeElement === menu.children[2]];
            """);

    [Fact]
    public Task Open_SupersededFocusOV40_DoesNotStealFocusFromNewDialog() =>
        VerifyAsync("""
            const timers = [];
            const original = window.setTimeout;
            try {
                window.setTimeout = (fn, delay, ...args) => {
                    if ([0, 75, 250].includes(delay)) { timers.push(fn); return 0; }
                    return original(fn, delay, ...args);
                };
                open();
            } finally { window.setTimeout = original; }
            const focused = document.activeElement === item;
            const input = host.appendChild(document.createElement('input'));
            input.focus();
            for (const callback of timers) callback();
            return [focused, document.activeElement === input];
            """);

    [Fact]
    public Task Scroll_StationaryTooltipOV41_SkipsRepeatedPlacement() =>
        VerifyAsync("""
            const tip = host.appendChild(document.createElement('div'));
            tip.setAttribute('popover', 'manual');
            tip.className = 'omni-tooltip';
            invoke('showTooltip', [tip, 60, 80]);
            await frame();
            const original = Object.assign;
            let writes = 0;
            try {
                Object.assign = (target, ...values) => {
                    if (target === tip.style) writes++;
                    return original(target, ...values);
                };
                for (let i = 0; i < 4; i++) {
                    window.dispatchEvent(new Event('scroll'));
                    await frame();
                }
                const stable = writes === 0;
                invoke('showTooltip', [tip, 140, 150]);
                return [stable, writes > 0 && parseFloat(tip.style.left) === 140];
            } finally {
                Object.assign = original;
                invoke('floatingPopoverClose', [tip]);
            }
            """);

    [Fact]
    public Task Close_OverlayBurstOV42_ReleasesObserversAndOrientationHooks() =>
        VerifyAsync("""
            const orientation = screen.orientation ?? window;
            const type = screen.orientation ? 'change' : 'orientationchange';
            const add = orientation.addEventListener;
            const remove = orientation.removeEventListener;
            const active = new Set();
            let peak = 0;
            orientation.addEventListener = function (name, listener, ...args) {
                if (name === type) active.add(listener);
                peak = Math.max(peak, active.size);
                return add.call(this, name, listener, ...args);
            };
            orientation.removeEventListener = function (name, listener, ...args) {
                if (name === type) active.delete(listener);
                return remove.call(this, name, listener, ...args);
            };
            try {
                for (let i = 0; i < 25; i++) {
                    open();
                    const tip = host.appendChild(document.createElement('div'));
                    tip.id = 'hint-' + i;
                    tip.setAttribute('popover', 'manual');
                    invoke('showTooltip', [tip, 0, 0, trigger, dotnet, i]);
                    orientation.dispatchEvent(new Event(type));
                    tip.remove();
                    invoke('contextMenuClose', [menu.id, false]);
                    await Promise.resolve();
                }
                await frame();
                return [peak === 1, active.size === 0 && !trigger.hasAttribute('aria-describedby')];
            } finally {
                orientation.addEventListener = add;
                orientation.removeEventListener = remove;
            }
            """);

    [Fact]
    public Task Navigate_StandaloneMenuOV39_MatchesLabelsWithoutInterceptingComposition() =>
        VerifyAsync("""
            const list = host.appendChild(document.createElement('div'));
            list.setAttribute('role', 'menu');
            list.innerHTML = '<button role="menuitem">Start</button>' +
                '<button role="menuitem"><span class="omni-menu-item-label">Éditer</span></button>';
            invoke('attachMenu', [list]);
            try {
                list.firstElementChild.focus();
                const press = isComposing => list.firstElementChild.dispatchEvent(
                    new KeyboardEvent('keydown', { key: 'e', isComposing, bubbles: true, cancelable: true }));
                const untouched = press(true) && document.activeElement === list.firstElementChild;
                const moved = !press(false) && document.activeElement === list.lastElementChild;
                invoke('detachMenu', [list]);
                list.firstElementChild.focus();
                return [untouched && moved, press(false) && document.activeElement === list.firstElementChild];
            } finally { invoke('detachMenu', [list]); }
            """);

    [Fact]
    public Task Type_EmbeddedMenuEditorOV39_PreservesInputAndCancelledKeys() =>
        VerifyAsync("""
            const list = host.appendChild(document.createElement('div'));
            list.setAttribute('role', 'menu');
            list.innerHTML = '<input aria-label="Filter"><button role="menuitem">Rename</button>' +
                '<button role="menuitem">Share</button>';
            invoke('attachMenu', [list]);
            try {
                const editor = list.firstElementChild;
                editor.focus();
                const key = () => new KeyboardEvent('keydown', { key: 's', bubbles: true, cancelable: true });
                const kept = editor.dispatchEvent(key()) && document.activeElement === editor;
                const command = list.children[1];
                command.focus();
                const cancelled = key();
                cancelled.preventDefault();
                command.dispatchEvent(cancelled);
                return [kept, document.activeElement === command];
            } finally { invoke('detachMenu', [list]); }
            """);

    [Fact]
    public Task Open_LateMenuItemOV40_RetriesOnlyWhileOpenerStillOwnsFocus() =>
        VerifyAsync("""
            const retries = [];
            const original = window.setTimeout;
            item.disabled = true;
            trigger.focus();
            try {
                window.setTimeout = (fn, delay, ...args) => {
                    if ([0, 75, 250].includes(delay)) { retries.push(fn); return 0; }
                    return original(fn, delay, ...args);
                };
                open();
            } finally { window.setTimeout = original; }
            item.disabled = false;
            const input = dialog.appendChild(document.createElement('input'));
            input.focus();
            retries[0]();
            const kept = document.activeElement === input;
            trigger.focus();
            retries[1]();
            return [kept, document.activeElement === item];
            """);

    [Fact]
    public Task Escape_DrawerBeforeTrapNV01_DismissesOnlyOnceAndReleasesHook() =>
        VerifyAsync("""
            const drawer = host.appendChild(document.createElement('aside'));
            drawer.dataset.open = '1';
            drawer.setAttribute('aria-modal', 'true');
            const backdrop = host.appendChild(document.createElement('div'));
            backdrop.className = 'omni-drawer-backdrop';
            let closes = 0;
            backdrop.addEventListener('click', () => closes++);
            const press = options => document.body.dispatchEvent(new KeyboardEvent('keydown',
                { key: 'Escape', bubbles: true, cancelable: true, ...options }));
            invoke('registerPanelMenuFlyout', ['nv-drawer', drawer]);
            try {
                press({ isComposing: true });
                press({ repeat: true });
                const closed = !press({}) && closes === 1;
                invoke('setupOverlay', ['ov-modal', dialog, { dotnet, method: 'parent' }]);
                press({});
                invoke('teardownOverlay', ['ov-modal']);
                invoke('unregisterPanelMenuFlyout', ['nv-drawer']);
                press({});
                return [closed, closes === 1 && calls.join() === 'parent'];
            } finally { invoke('unregisterPanelMenuFlyout', ['nv-drawer']); }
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
