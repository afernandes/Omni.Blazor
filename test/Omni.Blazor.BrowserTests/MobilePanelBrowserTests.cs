using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class MobilePanelBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("omni-datepicker-popover")]
    [InlineData("omni-daterange-popover")]
    public async Task MountCalendar_LateCleanup_DoesNotCloseNewGeneration(string css)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datepicker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var states = await page.EvaluateAsync<bool[]>("""
            async css => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const root = document.body.appendChild(document.createElement('div'));
                const dotnet = { invokeMethodAsync: async () => {} };
                function insert() {
                    const panel = document.createElement('div');
                    panel.className = css;
                    panel.setAttribute('popover', 'manual');
                    root.replaceChildren(panel);
                    return panel;
                }
                const key = 'calendar-test';
                try {
                    invoke('mountCalendar', [key, root, dotnet, 1, 4, null]);
                    const first = insert();
                    await Promise.resolve();
                    const opened = first.matches(':popover-open');
                    const second = insert();
                    invoke('mountCalendar', [key, root, dotnet, 3, 4, null]);
                    invoke('unregisterClickOutside', [key, 1]);
                    await Promise.resolve();
                    const stillOpen = second.matches(':popover-open');
                    invoke('unregisterClickOutside', [key, 3]);
                    const third = insert();
                    await Promise.resolve();
                    return [opened, stillOpen, third.matches(':popover-open')];
                } finally {
                    invoke('unregisterClickOutside', [key]);
                    root.remove();
                }
            }
            """, css);
        Assert.Equal(new[] { true, true, false }, states);
    }

    [Theory]
    [InlineData("select", ".omni-select-trigger", ".omni-select-panel")]
    [InlineData("select", ".omni-autocomplete-input", ".omni-autocomplete-panel")]
    [InlineData("datepicker", ".omni-datepicker-trigger", ".omni-datepicker-popover")]
    [InlineData("datepicker", ".omni-daterange-input", ".omni-daterange-popover")]
    public async Task Open_TouchRotationAndReducedHeight_KeepsPanelVisible(
        string route, string triggerSelector, string panelSelector)
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 390, height: 844);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.Locator($"{triggerSelector}:visible:enabled").First;
        await BrowserFixture.PositionControlAsync(trigger);
        await trigger.TapAsync();
        var panel = page.Locator($"{panelSelector}:popover-open");
        await Expect(panel).ToBeVisibleAsync();

        async Task VerifyBoundsAsync()
        {
            await using var ready = await page.WaitForFunctionAsync("""
                selector => {
                    const panel = document.querySelector(selector + ':popover-open');
                    if (!panel) return false;
                    const r = panel.getBoundingClientRect(), v = visualViewport;
                    return r.width > 30 && r.height > 30 && r.left >= v.offsetLeft - 1 &&
                        r.top >= v.offsetTop - 1 && r.right <= v.offsetLeft + v.width + 1 &&
                        r.bottom <= v.offsetTop + v.height + 1;
                }
                """, panelSelector, new() { Timeout = 5000 });
        }

        await VerifyBoundsAsync();
        await page.SetViewportSizeAsync(844, 390);
        await VerifyBoundsAsync();
        await page.SetViewportSizeAsync(844, 260);
        await VerifyBoundsAsync();
        if (context.Browser?.BrowserType.Name == "chromium")
        {
            var session = await context.NewCDPSessionAsync(page);
            await session.SendAsync("Emulation.setPageScaleFactor", new Dictionary<string, object> { ["pageScaleFactor"] = 2 });
            await page.WaitForFunctionAsync("visualViewport.scale > 1.9");
            await VerifyBoundsAsync();
            await session.DetachAsync();
        }
    }
}
