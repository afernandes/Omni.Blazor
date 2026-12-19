using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class OverlayInteractionBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Tab_DialogosAninhados_IgnoraControlesInertesEOcultosERestauraFoco()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.EvaluateAsync("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const host = document.createElement('div');
                host.innerHTML = '<button id="start-modal">Open</button><div role="dialog"><button id="open-child">Child</button></div>' +
                    '<div role="dialog"><div inert><input></div><input id="first-enabled"><button id="last-enabled">Done</button>' +
                    '<button tabindex="-1">Skip</button><button style="visibility:hidden">Hidden</button></div>';
                document.body.append(host);
                const [opener, parent, child] = host.children;
                opener.focus();
                invoke('setupOverlay', ['parent', parent]);
                invoke('setupOverlay', ['child', child]);
                window.closeLayer = id => invoke('teardownOverlay', [id]);
            }
            """);
        await Expect(page.Locator("#first-enabled")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Shift+Tab");
        await Expect(page.Locator("#last-enabled")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Tab");
        await Expect(page.Locator("#first-enabled")).ToBeFocusedAsync();
        await page.EvaluateAsync("closeLayer('child')");
        await Expect(page.Locator("#open-child")).ToBeFocusedAsync();
        await page.EvaluateAsync("closeLayer('parent')");
        await Expect(page.Locator("#start-modal")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Escape_PopoverAwaitingRegistration_PreservesLocalHandler()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var calls = await page.EvaluateAsync<string[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const host = document.createElement('div');
                host.innerHTML = '<div id="old-menu"></div><div class="omni-popover-open" data-omni-ppid="current"><button>Menu</button></div>';
                document.body.append(host);
                const calls = [];
                const dotnet = { invokeMethodAsync: async name => calls.push(name) };
                const trigger = host.querySelector('button');
                trigger.addEventListener('keydown', () => calls.push('local'));
                try {
                    invoke('registerClickOutside', ['old-menu', '#old-menu', dotnet]);
                    invoke('registerEsc', ['old-menu', dotnet, 'old']);
                    trigger.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
                    return calls;
                } finally {
                    invoke('unregisterEsc', ['old-menu']);
                    invoke('unregisterClickOutside', ['old-menu']);
                    host.remove();
                }
            }
            """);
        Assert.Equal(new[] { "local" }, calls);
    }

    [Fact]
    public async Task ContextMenu_ReusedElement_DismissesOnlyTheOpeningRevision()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/context-menu");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var calls = await page.EvaluateAsync<string[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const root = document.createElement('div');
                document.body.append(root);
                const calls = [];
                const dotnet = { invokeMethodAsync: async (...args) => calls.push(args.join('/')) };
                const open = () => invoke('contextMenuOpen', ['test-menu', root, 1, 1, false, false, dotnet]);
                const key = key => root.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true }));
                try {
                    root.dataset.omniMenuRevision = '4';
                    open();
                    root.dataset.omniMenuRevision = '5';
                    key('Escape');
                    open();
                    key('Tab');
                    document.body.dispatchEvent(new MouseEvent('mousedown', { bubbles: true }));
                    delete root.dataset.omniMenuRevision;
                    open();
                    key('Escape');
                    return calls;
                } finally {
                    invoke('contextMenuClose', ['test-menu', false]);
                    root.remove();
                }
            }
            """);
        Assert.Equal(new[] { "OnDismiss/4/true", "OnDismiss/5/false", "OnDismiss/5/false", "OnEsc" }, calls);
    }

    [Fact]
    public async Task Escape_DialogIdentityAndDisabledDismissal_RespectCurrentLayer()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var calls = await page.EvaluateAsync<string[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const host = document.createElement('div');
                const button = document.createElement('button');
                host.append(button);
                document.body.append(host);
                const calls = [];
                const dotnet = { invokeMethodAsync: async (name, id) => calls.push(name + '/' + id) };
                const escape = () => button.dispatchEvent(new KeyboardEvent('keydown',
                    { key: 'Escape', cancelable: true, bubbles: true }));
                try {
                    invoke('setupOverlay', ['first', host, { dotnet, method: 'close', includeId: true }]);
                    escape();
                    invoke('teardownOverlay', ['first']);
                    button.setAttribute('data-omni-cancel', '');
                    button.onclick = () => calls.push('cancel');
                    invoke('setupOverlay', ['locked', host, false]);
                    escape();
                    invoke('teardownOverlay', ['locked']);
                    invoke('setupOverlay', ['enabled', host, { dotnet, method: 'close', includeId: true }]);
                    escape();
                    return calls;
                } finally {
                    for (const id of ['first', 'locked', 'enabled']) invoke('teardownOverlay', [id]);
                    host.remove();
                }
            }
            """);
        Assert.Equal(new[] { "close/first", "cancel" }, calls);
    }

    [Fact]
    public async Task Dialog_CompositionInNestedDialog_PreservesFocusUntilCommittedKeys()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trace = await page.EvaluateAsync<string[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const root = document.createElement('div');
                root.innerHTML = `
                    <button id="launch">Launch</button>
                    <section id="parent"><button id="childLaunch">Open</button></section>
                    <section id="child"><input id="entry">
                        <button data-omni-default>Save</button>
                        <button id="cancel" data-omni-cancel>Cancel</button>
                    </section>`;
                document.body.append(root);
                const trace = [];
                const get = id => root.querySelector('#' + id);
                const recordFocus = () => trace.push(document.activeElement.id);
                const press = (key, isComposing = false, shiftKey = false) =>
                    document.activeElement.dispatchEvent(new KeyboardEvent('keydown',
                        { key, isComposing, shiftKey, bubbles: true, cancelable: true }));
                try {
                    get('launch').focus();
                    invoke('setupOverlay', ['parent', get('parent')]);
                    invoke('setupOverlay', ['child', get('child')]);
                    get('child').onclick = e => trace.push(e.target.textContent);
                    get('launch').focus();
                    recordFocus();
                    press('Tab', false, true);
                    recordFocus();
                    press('Tab');
                    recordFocus();
                    get('child').setAttribute('data-omni-enter-as-tab', 'true');
                    press('Enter', true);
                    recordFocus();
                    get('child').removeAttribute('data-omni-enter-as-tab');
                    press('Enter', true);
                    press('Escape', true);
                    recordFocus();
                    press('Enter');
                    press('Escape');
                    invoke('teardownOverlay', ['child']);
                    recordFocus();
                    invoke('teardownOverlay', ['parent']);
                    recordFocus();
                    return trace;
                } finally {
                    invoke('teardownOverlay', ['child']);
                    invoke('teardownOverlay', ['parent']);
                    root.remove();
                }
            }
            """);
        Assert.Equal(["entry", "cancel", "entry", "entry", "entry", "Save", "Cancel", "childLaunch", "launch"], trace);
    }

    [Fact]
    public async Task VirtualKeyboard_NarrowTouchScreen_TypesAndDeletesWithoutOverflow()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true);
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(360, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/virtual-keyboard");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.Locator(".vkb-demo").First;
        var input = demo.Locator("input");
        var key = demo.GetByText("a", new() { Exact = true });
        await Expect(key).ToBeVisibleAsync();
        // The mobile sidebar collapses after first render. Measure the settled layout.
        await using var fits = await page.WaitForFunctionAsync("""
            () => [...document.querySelector('.vkb-demo').querySelectorAll('button')].every(button => {
                const rect = button.getBoundingClientRect();
                return rect.width > 0 && rect.left >= 0 && rect.right <= document.documentElement.clientWidth;
            })
            """);
        await key.TapAsync();
        await Expect(input).ToHaveValueAsync("a");
        await demo.GetByText("⌫", new() { Exact = true }).TapAsync();
        await Expect(input).ToHaveValueAsync("");
    }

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
                    function escape(isComposing = false) {
                        host.querySelector('button').dispatchEvent(new KeyboardEvent('keydown',
                            { key: 'Escape', isComposing, cancelable: true, bubbles: true }));
                    }
                    escape(true);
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
    public async Task Dispose_RepeatedInputAndOptionMounts_ReleasesListenersAndObservers()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var counts = await page.EvaluateAsync<int[]>("""
            async () => {
                const load = name => import(new URL('_content/Omni.Blazor/js/modules/omni-' + name + '.js', document.baseURI));
                const inputs = await load('inputs');
                const overlay = await load('overlay');
                const anchor = document.createElement('div');
                anchor.innerHTML = '<input role="combobox"><div role="listbox"></div>';
                document.body.append(anchor);
                const [input, panel] = anchor.children;
                const observers = new Set();
                const listeners = [];
                const Observer = window.MutationObserver;
                window.MutationObserver = class extends Observer {
                    observe(target, options) {
                        if (target === panel) observers.add(this);
                        super.observe(target, options);
                    }
                    disconnect() { observers.delete(this); super.disconnect(); }
                };
                for (const el of [input, panel]) {
                    const add = el.addEventListener.bind(el), remove = el.removeEventListener.bind(el);
                    el.addEventListener = (type, fn, options) => {
                        listeners.push({el, type, fn});
                        add(type, fn, options);
                    };
                    el.removeEventListener = (type, fn, options) => {
                        const i = listeners.findIndex(x => x.el === el && x.type === type && x.fn === fn);
                        if (i >= 0) listeners.splice(i, 1);
                        remove(type, fn, options);
                    };
                }
                try {
                    let cycles = 0;
                    for (; cycles < 25; cycles++) {
                        const handles = [inputs.invoke('mountMask', [input]), inputs.invoke('mountCalendarKeys', [panel]),
                            inputs.invoke('mountChoiceKeys', [panel]), overlay.invoke('mountOptionPanel', [panel])];
                        if (observers.size !== 2 || listeners.length < 4) throw Error('Registration missing');
                        for (const handle of handles.reverse()) handle.dispose();
                        const key = new KeyboardEvent('keydown', {key: 'ArrowDown', cancelable: true});
                        if (!input.dispatchEvent(key) || listeners.length || observers.size) break;
                    }
                    return [cycles, listeners.length, observers.size];
                } finally {
                    window.MutationObserver = Observer;
                    anchor.remove();
                }
            }
            """);
        Assert.Equal(new[] { 25, 0, 0 }, counts);
    }

    [Theory]
    [InlineData("listbox")]
    [InlineData("dialog")]
    [InlineData("menu")]
    public async Task Open_LowViewport_KeepsAnchorVisibleAndContentScrollable(string role)
    {
        await using var context = await fixture.CreateContextAsync(width: 400, height: 360);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var geometry = await page.EvaluateAsync<bool[]>("""
            async role => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const anchor = document.body.appendChild(document.createElement('button'));
                anchor.style.cssText = 'position:fixed;top:160px;left:20px;width:320px;height:40px;z-index:99998';
                anchor.setAttribute('aria-controls', 'short-panel');
                const panel = document.body.appendChild(document.createElement('div'));
                panel.id = 'short-panel';
                panel.role = role;
                panel.style.cssText = 'position:fixed;width:320px;box-sizing:border-box;z-index:99999;transition:none';
                panel.innerHTML = '<div style="height:500px">Content</div>';
                try {
                    if (role === 'menu') invoke('contextMenuOpen', [panel.id, panel, 0, 0, true, false, null]);
                    else {
                        panel.setAttribute('popover', 'manual');
                        invoke('floatingPopoverOpen', [anchor, panel, 4]);
                    }
                    const rect = panel.getBoundingClientRect();
                    panel.scrollTop = 50;
                    return [document.elementFromPoint(100, 180) === anchor,
                        rect.top >= 0 && rect.bottom <= innerHeight && (rect.bottom <= 160 || rect.top >= 200),
                        rect.height > 80 && panel.scrollTop > 0];
                } finally {
                    if (role === 'menu') invoke('contextMenuClose', [panel.id, false]);
                    else invoke('floatingPopoverClose', [panel]);
                    panel.remove();
                    anchor.remove();
                }
            }
            """, role);
        Assert.Equal(new[] { true, true, true }, geometry);
    }

    [Fact]
    public async Task Dispose_PendingScrollAndResize_StopsCallbacksAndDetachesGlobalListeners()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var counts = await page.EvaluateAsync<int[]>("""
            async () => {
                const load = name => import(new URL('_content/Omni.Blazor/js/modules/omni-' + name + '.js', document.baseURI));
                const scroll = await load('scroll');
                const overlay = await load('overlay');
                const el = document.body.appendChild(document.createElement('div'));
                el.id = 'scroll-probe';
                el.style.cssText = 'height:80px;overflow:auto';
                el.innerHTML = '<div style="height:400px;transition:none"></div>';
                const panel = document.body.appendChild(document.createElement('div'));
                panel.setAttribute('popover', 'manual');
                const listeners = new Map();
                let registering = false;
                const capture = options => options === true || !!options?.capture;
                const add = window.addEventListener, remove = window.removeEventListener;
                const Observer = window.ResizeObserver;
                const active = new Set();
                let late, calls = 0;
                const receiver = { invokeMethodAsync: async () => { calls++; } };
                window.ResizeObserver = class extends Observer {
                    constructor(callback) { super(callback); this.callback = callback; }
                    observe(target) {
                        if (target === el || target === panel) active.add(this);
                        if (target === el) late = this.callback;
                        super.observe(target);
                    }
                    disconnect() { active.delete(this); super.disconnect(); }
                };
                window.addEventListener = function (type, fn, options) {
                    if (registering && (type === 'scroll' || type === 'resize'))
                        listeners.set(type, { fn, capture: capture(options) });
                    add.call(this, type, fn, options);
                };
                window.removeEventListener = function (type, fn, options) {
                    const registered = listeners.get(type);
                    if (registered?.fn === fn && registered.capture === capture(options)) listeners.delete(type);
                    remove.call(this, type, fn, options);
                };
                try {
                    const first = scroll.invoke('observeScrollPosition', ['#scroll-probe', receiver]);
                    el.dispatchEvent(new Event('scroll'));
                    scroll.invoke('unobserveScrollPosition', [first]);
                    scroll.invoke('observeSparklineSize', [el, receiver]);
                    scroll.invoke('unobserveSparklineSize', [el]);
                    late([{contentRect: {width: 50, height: 20}}]);
                    registering = true;
                    overlay.invoke('floatingPopoverOpen', [el, panel, 4]);
                    registering = false;
                    const registered = listeners.size;
                    window.dispatchEvent(new Event('resize'));
                    overlay.invoke('floatingPopoverClose', [panel]);
                    await new Promise(requestAnimationFrame);
                    const stale = calls;
                    const live = scroll.invoke('observeScrollPosition', ['#scroll-probe', receiver]);
                    await new Promise(requestAnimationFrame);
                    el.firstChild.style.height = '800px';
                    for (let frame = 0; calls - stale < 2 && frame < 60; frame++)
                        await new Promise(requestAnimationFrame);
                    scroll.invoke('unobserveScrollPosition', [live]);
                    return [registered, listeners.size, active.size, stale, calls - stale];
                } finally {
                    window.addEventListener = add;
                    window.removeEventListener = remove;
                    window.ResizeObserver = Observer;
                    panel.remove();
                    el.remove();
                }
            }
            """);
        Assert.Equal(new[] { 2, 0, 0, 0, 2 }, counts);
    }

    [Fact]
    public async Task FloatingPanel_TouchRotationAndZoom_StaysWithinVisualViewport()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 390, height: 844);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.EvaluateAsync("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const trigger = document.body.appendChild(document.createElement('button'));
                trigger.id = 'touch-trigger';
                trigger.style.cssText = 'position:fixed;top:24px;left:20px;width:120px;height:36px;z-index:99999';
                const panel = document.body.appendChild(document.createElement('div'));
                panel.id = 'touch-panel';
                panel.setAttribute('popover', 'manual');
                panel.style.cssText = 'position:fixed;width:650px;height:460px;box-sizing:border-box;transition:none';
                panel.innerHTML = '<div style="height:800px">Panel</div>';
                trigger.onclick = () => invoke('floatingPopoverOpen', [trigger, panel, 4]);
            }
            """);
        await page.Locator("#touch-trigger").TapAsync();
        const string fits = """
            () => {
                const panel = document.querySelector('#touch-panel');
                const r = panel.getBoundingClientRect(), v = visualViewport;
                return r.height >= 80 && r.width > 100 && r.left >= v.offsetLeft && r.top >= v.offsetTop &&
                    r.right <= v.offsetLeft + v.width + 1 && r.bottom <= v.offsetTop + v.height + 1 &&
                    panel.scrollHeight > panel.clientHeight;
            }
            """;
        await page.WaitForFunctionAsync(fits);
        await page.SetViewportSizeAsync(844, 390);
        await page.WaitForFunctionAsync(fits);
        await page.SetViewportSizeAsync(844, 260);
        await page.WaitForFunctionAsync(fits);
        if (context.Browser?.BrowserType.Name == "chromium")
        {
            await page.SetViewportSizeAsync(844, 390);
            var session = await context.NewCDPSessionAsync(page);
            await session.SendAsync("Emulation.setPageScaleFactor", new Dictionary<string, object> { ["pageScaleFactor"] = 2 });
            await page.WaitForFunctionAsync("visualViewport.scale > 1.9");
            await page.WaitForFunctionAsync(fits, null, new() { Timeout = 3000 });
            await session.DetachAsync();
        }
    }

    [Fact]
    public async Task Popover_ShallowContainer_KeepsTriggerClickableAndRestoresPreferredSide()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.Locator(".omni-popover-wrap").First).ToHaveCSSAsync("position", "relative");
        var results = await page.EvaluateAsync<bool[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const outer = document.createElement('div');
                outer.style.cssText = 'position:fixed;z-index:99999;top:20px;left:20px;width:350px;height:76px;overflow:hidden;transition:none';
                outer.innerHTML = '<div class="omni-popover-wrap" style="margin:20px">' +
                    '<button style="width:70px;height:36px">Open</button>' +
                    '<div class="omni-popover omni-popover-bottom" style="height:44px;animation:none">Menu</div></div>';
                document.body.append(outer);
                try {
                    const panel = outer.querySelector('.omni-popover');
                    const button = outer.querySelector('button');
                    invoke('popoverAutoFlip', [panel.parentElement]);
                    const menu = panel.getBoundingClientRect();
                    const trigger = button.getBoundingClientRect();
                    const clear = menu.left >= trigger.right && menu.right <= outer.getBoundingClientRect().right;
                    const hit = document.elementFromPoint(trigger.left + 30, trigger.top + 18) === button;
                    outer.style.height = '260px';
                    invoke('popoverAutoFlip', [panel.parentElement]);
                    return [clear, hit, panel.getBoundingClientRect().top >= trigger.bottom];
                } finally { outer.remove(); }
            }
            """);
        Assert.Equal(new[] { true, true, true }, results);
    }

    [Fact]
    public async Task Popover_NestedClippingContainers_StaysInsideIntersectionAndRecoversOnResize()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.Locator(".omni-popover-wrap").First).ToHaveCSSAsync("position", "relative");
        var results = await page.EvaluateAsync<bool[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const outer = document.createElement('div');
                outer.style.cssText = 'transition-property:none;position:fixed;top:20px;left:20px;width:180px;height:140px;overflow:hidden';
                outer.innerHTML = '<div style="overflow:auto;width:600px;height:500px">' +
                    '<div style="position:relative;width:40px;margin:60px 0 0 110px;height:24px">' +
                    '<div class="omni-popover omni-popover-bottom" style="width:300px;animation:none">' +
                    '<div style="height:220px">Content</div></div></div></div>';
                document.body.append(outer);
                try {
                    const panel = outer.querySelector('.omni-popover');
                    invoke('popoverAutoFlip', [panel.parentElement]);
                    const r = panel.getBoundingClientRect();
                    const clip = outer.getBoundingClientRect();
                    const inside = r.left >= clip.left && r.right <= clip.right && r.top >= clip.top && r.bottom <= clip.bottom;
                    const scrollable = panel.scrollHeight > panel.clientHeight && getComputedStyle(panel).overflowY === 'auto';
                    outer.style.width = '600px';
                    outer.style.height = '500px';
                    invoke('popoverAutoFlip', [panel.parentElement]);
                    return [inside, scrollable, panel.offsetWidth === 300 && panel.offsetHeight >= 220];
                } finally { outer.remove(); }
            }
            """);
        Assert.Equal(new[] { true, true, true }, results);
    }

    [Fact]
    public async Task Menu_KeyboardInPopover_SkipsDisabledItemsAndWraps()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/popover");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "Mais opções", Exact = true }).First;
        await trigger.FocusAsync();
        await trigger.PressAsync("Enter");
        var panel = page.GetByRole(AriaRole.Dialog, new() { Name = "Mais opções" });
        var items = panel.GetByRole(AriaRole.Menuitem);
        await Expect(items.First).ToHaveAttributeAsync("tabindex", "0");
        await items.Nth(1).EvaluateAsync("item => item.disabled = true");
        await page.Keyboard.PressAsync("Tab");
        await Expect(items.First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(items.Nth(2)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("End");
        await Expect(items.Last).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(items.First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowUp");
        await Expect(items.Last).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Home");
        await Expect(items.First).ToBeFocusedAsync();
        await Expect(panel.Locator("[role=menuitem][tabindex='0']")).ToHaveCountAsync(1);
        await page.Keyboard.PressAsync("Escape");
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Drawer_NarrowViewport_KeepsVariantSelectorReachable()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true);
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(360, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/wireframes/drawer-variants");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var drawer = page.Locator(".omni-drawer").First;
        await Expect(drawer).ToHaveAttributeAsync("inert", "");
        var group = page.GetByRole(AriaRole.Group, new() { Name = "Variante do Drawer" });
        foreach (var variant in new[] { "Persistent", "Mini", "Temporary", "Responsive" })
        {
            var button = group.GetByRole(AriaRole.Button, new() { Name = variant, Exact = true });
            await button.ClickAsync();
            await Expect(button).ToHaveAttributeAsync("aria-pressed", "true");
            await Expect(drawer).ToHaveAttributeAsync("data-variant", variant.ToLowerInvariant());
            if (variant is "Temporary" or "Responsive") await Expect(drawer).ToHaveAttributeAsync("inert", "");
            await page.WaitForFunctionAsync("""
                () => {
                    const main = document.querySelector('.omni-main');
                    return main.scrollWidth <= main.clientWidth + 1;
                }
                """);
        }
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
        await BrowserFixture.PositionControlAsync(help);
        await help.HoverAsync();
        var tip = page.GetByRole(AriaRole.Tooltip);
        await Expect(tip).ToBeVisibleAsync();
        await Expect(tip).ToBeInViewportAsync(new() { Ratio = 0.99f });
    }
}
