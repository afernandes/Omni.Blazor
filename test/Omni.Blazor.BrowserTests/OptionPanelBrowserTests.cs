using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class OptionPanelBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData(".omni-select-trigger")]
    [InlineData(".omni-autocomplete-input")]
    public async Task Escape_OpenOptionsInDialog_ClosesOptionsBeforeDialog(string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.Locator($".omni-section-demo {selector}").First;
        await trigger.EvaluateAsync("""
            async trigger => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                window.dialogEscapes = 0;
                const dotnet = { invokeMethodAsync: async () => { window.dialogEscapes++; } };
                invoke('setupOverlay', ['test-options', trigger.parentElement, { dotnet }]);
            }
            """);
        try
        {
            await trigger.ClickAsync();
            await trigger.FocusAsync();
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
            await page.Keyboard.PressAsync("Escape");
            Assert.Equal(0, await page.EvaluateAsync<int>("window.dialogEscapes"));
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
            await page.Keyboard.PressAsync("Escape");
            Assert.Equal(1, await page.EvaluateAsync<int>("window.dialogEscapes"));
        }
        finally
        {
            await page.EvaluateAsync("""
                async () => {
                    const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                    invoke('teardownOverlay', ['test-options']);
                }
                """);
        }
    }

    [Theory]
    [InlineData("ArrowDown")]
    [InlineData("ArrowUp")]
    public async Task Select_OpeningWithArrow_PreventsPageScroll(string key)
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByTestId("select-interactive").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        var trigger = page.GetByRole(AriaRole.Combobox, new() { Name = "Ano", Exact = true });
        await trigger.EvaluateAsync("""
            e => {
                window.addEventListener('keydown', event => {
                    e.dataset.prevented = String(event.defaultPrevented);
                }, { once: true });
            }
            """);
        await trigger.FocusAsync();
        await BrowserFixture.PositionControlAsync(trigger);
        await Expect(trigger).ToBeInViewportAsync();
        var top = await trigger.EvaluateAsync<double>("e => e.getBoundingClientRect().top");
        await page.Keyboard.PressAsync(key);
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        Assert.Equal("true", await trigger.GetAttributeAsync("data-prevented"));
        await Expect(trigger).ToBeFocusedAsync();
        Assert.InRange(await trigger.EvaluateAsync<double>("e => e.getBoundingClientRect().top"), top - 1, top + 1);
    }

    [Fact]
    public async Task ArrowDown_LastRemoteOption_RevealsNextPageWithoutLosingFocus()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 540);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByTestId("select-interactive").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        var trigger = page.GetByRole(AriaRole.Combobox, new() { Name = "Categoria remota", Exact = true });
        await BrowserFixture.PositionControlAsync(trigger);
        await trigger.PressAsync("ArrowDown");
        var list = page.GetByRole(AriaRole.Listbox, new() { Name = "Categoria remota", Exact = true });
        var options = list.GetByRole(AriaRole.Option);
        await Expect(options).ToHaveCountAsync(4);
        await trigger.PressAsync("End");
        await Expect(trigger).ToHaveAttributeAsync("aria-activedescendant", (await options.Last.GetAttributeAsync("id"))!);
        await BrowserFixture.PositionControlAsync(trigger);
        await trigger.PressAsync("ArrowDown");
        var next = options.Nth(4);
        await Expect(next).ToBeInViewportAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-activedescendant", (await next.GetAttributeAsync("id"))!);
        await Expect(trigger).ToBeFocusedAsync();
        await trigger.PressAsync("Escape");
        await Expect(list).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(".omni-select-trigger")]
    [InlineData(".omni-autocomplete-input")]
    public async Task Listbox_KeyboardAndClipping_ExposesVisibleActiveOption(string selector)
    {
        await using var context = await fixture.CreateContextAsync(width: 390, height: 510);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByTestId("select-interactive").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        var trigger = page.Locator($".omni-section-demo {selector}").First;
        await trigger.EvaluateAsync("""
            e => {
                e.closest('.omni-section-demo').style.overflow = 'hidden';
            }
            """);
        await BrowserFixture.PositionControlAsync(trigger, "end");
        await trigger.ClickAsync();
        var panel = page.Locator(".omni-section-demo [role=listbox]:visible").First;
        await Expect(panel.Locator("[role=option]").First).ToBeVisibleAsync();
        await Expect(panel.Locator("xpath=..")).ToHaveAttributeAsync("popover", "manual");
        await Expect(trigger).ToHaveAttributeAsync("aria-controls", (await panel.GetAttributeAsync("id"))!);
        await Expect(panel.Locator("xpath=..")).ToBeVisibleAsync();
        await trigger.FocusAsync();
        await page.Keyboard.PressAsync("End");
        var last = panel.Locator("[role=option]").Last;
        await Expect(trigger).ToHaveAttributeAsync("aria-activedescendant", (await last.GetAttributeAsync("id"))!);
        await Expect(last).ToBeInViewportAsync();
        Assert.True(await last.EvaluateAsync<bool>("""
            e => {
                const r = e.getBoundingClientRect();
                return e.contains(document.elementFromPoint(r.x + r.width / 2, r.y + r.height / 2));
            }
            """));
        await trigger.PressAsync("Home");
        await Expect(trigger).ToHaveAttributeAsync("aria-activedescendant",
            (await panel.Locator("[role=option]").First.GetAttributeAsync("id"))!);
        await Expect(panel.Locator("[role=option]").First).ToBeInViewportAsync();
        await Expect(trigger).ToBeFocusedAsync();
        await trigger.PressAsync("Escape");
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.Null(await trigger.GetAttributeAsync("aria-activedescendant"));
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData("mountSelectTrigger", "omni-select-panel", false)]
    [InlineData("mountSelectTrigger", "omni-select-panel", true)]
    [InlineData("mountAutoCompleteTrigger", "omni-autocomplete-panel", false)]
    [InlineData("mountAutoCompleteTrigger", "omni-autocomplete-panel", true)]
    public async Task MountTrigger_PanelReplacedOrDisposed_ReleasesPreviousNavigation(
        string method, string panelClass, bool alreadyOpen)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var states = await page.EvaluateAsync<bool[]>("""
            async ({method, panelClass, alreadyOpen}) => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const root = document.body.appendChild(document.createElement('div'));
                const trigger = root.appendChild(document.createElement('button'));
                trigger.setAttribute('role', 'combobox');
                const panel = document.createElement('div');
                panel.className = panelClass;
                if (alreadyOpen) root.append(panel);
                const handled = () => !trigger.dispatchEvent(new KeyboardEvent('keydown', { key: 'Home', cancelable: true }));
                const handle = invoke(method, [trigger]);
                try {
                    const results = [handled()];
                    root.append(panel);
                    await Promise.resolve();
                    results.push(handled());
                    const replacement = panel.cloneNode();
                    panel.replaceWith(replacement);
                    await Promise.resolve();
                    results.push(handled());
                    replacement.remove();
                    await Promise.resolve();
                    results.push(handled());
                    root.append(panel);
                    await Promise.resolve();
                    handle.dispose();
                    results.push(handled());
                    return results;
                } finally {
                    handle.dispose();
                    root.remove();
                }
            }
            """, new { method, panelClass, alreadyOpen });
        Assert.Equal(new[] { alreadyOpen, true, true, false, false }, states);
    }
}
