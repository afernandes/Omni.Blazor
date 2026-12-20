using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class InteractionMetricsBrowserTests(BrowserFixture fixture, ITestOutputHelper output)
{
    [Fact]
    public async Task Open_KeyboardAfterWarmup_RendersAndReleasesListbox()
    {
        await using var context = await fixture.CreateContextAsync(width: 1280, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByTestId("select-interactive").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        var trigger = page.GetByRole(AriaRole.Combobox, new() { Name = "Ano", Exact = true });
        await trigger.FocusAsync();
        await BrowserFixture.PositionControlAsync(trigger);
        var delay = await ConfigureUplinkAsync(page);
        var chromium = context.Browser?.BrowserType.Name == "chromium";
        var cdp = chromium ? await context.NewCDPSessionAsync(page) : null;
        var updates = new List<double>();
        var ready = new List<double>();
        var frames = new List<double>();
        const int warmup = 5;
        const int samples = 30;
        var settle = Environment.GetEnvironmentVariable("OMNI_METRIC_SETTLE") == "1";
        for (var i = 0; i < warmup + samples; i++)
        {
            if (i == warmup) await SampleAsync(cdp, "before");
            if (settle)
                await page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");
            await trigger.EvaluateAsync("""
                el => {
                    el.addEventListener('keydown', () => {
                        const start = performance.now();
                        el.measureOpen = new Promise(resolve => {
                            const observer = new MutationObserver(() => {
                                if (el.getAttribute('aria-expanded') !== 'true') return;
                                observer.disconnect();
                                const updated = performance.now() - start;
                                const panel = document.getElementById(el.getAttribute('aria-controls'))?.closest('.omni-select-panel');
                                if (!panel) return resolve([]);
                                const positioned = () => !panel.showPopover ||
                                    (panel.style.top && panel.style.visibility === 'visible' && panel.matches(':popover-open'));
                                let mounted = positioned() ? updated : null;
                                const layout = new MutationObserver(() => {
                                    if (mounted === null && positioned()) mounted = performance.now() - start;
                                });
                                layout.observe(panel, { attributes: true, attributeFilter: ['style', 'popover'] });
                                const check = () => {
                                    if (mounted !== null && panel.getBoundingClientRect().height > 0 &&
                                        getComputedStyle(panel).visibility === 'visible') {
                                        layout.disconnect();
                                        resolve([updated, mounted, performance.now() - start]);
                                    } else if (performance.now() - start < 5000) {
                                        requestAnimationFrame(check);
                                    } else {
                                        layout.disconnect();
                                        resolve([]);
                                    }
                                };
                                requestAnimationFrame(check);
                            });
                            observer.observe(el, { attributes: true, attributeFilter: ['aria-expanded'] });
                        });
                    }, { capture: true, once: true });
                }
                """);
            await page.Keyboard.PressAsync("ArrowDown");
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
            var timings = await trigger.EvaluateAsync<double[]>("el => el.measureOpen");
            Assert.Equal(3, timings.Length);
            Assert.True(timings[2] >= timings[1]);
            Assert.True(timings[1] >= timings[0]);
            if (i >= warmup)
            {
                updates.Add(timings[0]);
                ready.Add(timings[1]);
                frames.Add(timings[2]);
            }
            var id = await trigger.GetAttributeAsync("aria-controls");
            Assert.False(string.IsNullOrEmpty(id));
            await page.Keyboard.PressAsync("Escape");
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
            await Expect(page.Locator($"[id='{id}']")).ToHaveCountAsync(0);
            await Expect(trigger).ToBeFocusedAsync();
        }
        if (delay > 0) Assert.True(await page.EvaluateAsync<int>("window.delayedMessages") >= samples);
        output.WriteLine($"metrics uplinkMs={delay} settle={settle}");
        await SampleAsync(cdp, "after");
        if (cdp is not null) await cdp.DetachAsync();
        Report("dom", updates);
        Report("position", ready);
        Report("frame", frames);
    }

    private static async Task<int> ConfigureUplinkAsync(IPage page)
    {
        var delay = int.Parse(Environment.GetEnvironmentVariable("OMNI_METRIC_UPLINK_MS") ?? "0",
            System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(delay, 0, 500);
        if (delay > 0)
        {
            // Simulate only the client-to-server leg of this page's Blazor socket.
            await page.EvaluateAsync("""
                delay => {
                    const send = WebSocket.prototype.send;
                    window.delayedMessages = 0;
                    WebSocket.prototype.send = function(data) {
                        if (!new URL(this.url).pathname.endsWith('/_blazor')) return send.call(this, data);
                        const payload = ArrayBuffer.isView(data)
                            ? new Uint8Array(data.buffer, data.byteOffset, data.byteLength).slice()
                            : data instanceof ArrayBuffer ? data.slice(0) : data;
                        setTimeout(() => {
                            if (this.readyState !== WebSocket.OPEN) return;
                            send.call(this, payload);
                            window.delayedMessages++;
                        }, delay);
                    };
                }
                """, delay);
        }
        return delay;
    }

    [Theory]
    [InlineData("select", ".omni-section-demo .omni-autocomplete-input", ".omni-autocomplete-panel")]
    [InlineData("selection-extras", ".omni-multiselect-trigger", ".omni-multiselect-popover")]
    [InlineData("entity-picker", "[data-testid=entity-picker-local] .omni-entity-picker-trigger", ".omni-entity-picker-panel")]
    public async Task Open_PointerAfterWarmup_ShowsAndDismissesPanel(string route, string selector, string panel)
    {
        await using var context = await fixture.CreateContextAsync(width: 1280, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var delay = await ConfigureUplinkAsync(page);
        var trigger = page.Locator(selector).First;
        var visible = page.Locator($"{panel}:visible");
        List<double> values = [];
        for (var i = 0; i < 12; i++)
        {
            await trigger.EvaluateAsync("""
                (el, selector) => {
                    el.blur();
                    el.addEventListener('pointerdown', () => {
                        const start = performance.now();
                        el.openFrame = new Promise(resolve => {
                            const check = () => {
                                const shown = [...document.querySelectorAll(selector)].some(panel =>
                                    panel.getBoundingClientRect().height > 0 && getComputedStyle(panel).visibility === 'visible' &&
                                    (selector !== '.omni-autocomplete-panel' || !panel.showPopover || panel.matches(':popover-open')));
                                if (shown) resolve(performance.now() - start);
                                else if (performance.now() - start < 5000) requestAnimationFrame(check);
                                else resolve(-1);
                            };
                            requestAnimationFrame(check);
                        });
                    }, { once: true });
                }
                """, panel);
            await trigger.ClickAsync();
            await Expect(visible).ToHaveCountAsync(1);
            var elapsed = await trigger.EvaluateAsync<double>("el => el.openFrame");
            Assert.True(elapsed >= 0);
            if (i >= 2) values.Add(elapsed);
            // WebKit does not necessarily focus a clicked button. Send Escape
            // after the picker owns focus, outside the measured interval.
            if (route == "entity-picker")
                await Expect(visible.Locator("input[role=combobox]")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Escape");
            await Expect(visible).ToHaveCountAsync(0);
            if (route == "entity-picker")
            {
                await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
                await Expect(trigger).ToBeFocusedAsync();
            }
        }
        if (delay > 0) Assert.True(await page.EvaluateAsync<int>("window.delayedMessages") >= values.Count);
        Report(panel, values);
    }

    private async Task SampleAsync(ICDPSession? session, string stage)
    {
        if (session is null) return;
        await session.SendAsync("HeapProfiler.collectGarbage");
        var heap = await session.SendAsync("Runtime.getHeapUsage");
        var dom = await session.SendAsync("Memory.getDOMCounters");
        output.WriteLine($"metrics {stage} heap={heap} dom={dom}");
    }

    private void Report(string stage, List<double> values)
    {
        values.Sort();
        double Percentile(double p) => values[(int)Math.Ceiling(values.Count * p) - 1];
        output.WriteLine($"metrics {stage} samples={values.Count} p50={Percentile(.50):F2} p95={Percentile(.95):F2} ms");
    }
}
