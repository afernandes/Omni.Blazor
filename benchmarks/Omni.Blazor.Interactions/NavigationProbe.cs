using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.Interactions;

internal sealed class NavigationProbe
{
    internal List<WeakReference> References { get; } = [];

    internal static async Task RunAsync(IBrowser browser, string url, CircuitCounters counters, bool prolonged)
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(url + "/audit/end");
        var cdp = browser.BrowserType.Name == "chromium" ? await context.NewCDPSessionAsync(page) : null;
        await using var tracked = await page.EvaluateHandleAsync("() => []");
        int cycles = cdp is null ? 25 : prolonged ? 500 : 100;
        for (int i = 0; i < cycles; i++)
        {
            await page.Locator("a[href='/audit/edit']").ClickAsync();
            await page.Locator("tbody button").Filter(new() { HasText = "Editar" }).ClickAsync();
            await Expect(page.Locator("input[name=Name]")).ToHaveValueAsync("Ana");
            if (cdp is not null)
                await tracked.EvaluateAsync("refs => refs.push(new WeakRef(document.querySelector('input[name=Name]')))");
            // The modal blocks pointer interaction with the navigation bar.
            await page.EvaluateAsync("() => Blazor.navigateTo('/audit/list')");
            await Expect(page.Locator(".omni-overlay-backdrop")).ToHaveCountAsync(0);
            await Expect(page.Locator("#typing input")).ToBeVisibleAsync();
            if (cdp is not null)
            {
                await tracked.EvaluateAsync("refs => refs.push(new WeakRef(document.querySelector('#workload')))");
                if (i % 10 == 9)
                {
                    await page.Locator("a[href='/audit/end']").ClickAsync();
                    await Expect(page.Locator("#collect")).ToBeVisibleAsync();
                    await SampleBrowserAsync(cdp, tracked, i + 1);
                    // Only keep the current batch of probes. Accumulating WeakRefs inflates the measured heap.
                    await tracked.EvaluateAsync("refs => { refs.length = 0; }");
                }
            }
        }

        if (cdp is null)
            await page.Locator("a[href='/audit/end']").ClickAsync();
        else
            await cdp.DetachAsync();
        await page.Locator("#collect").ClickAsync();
        await Expect(page.Locator("#result")).ToHaveTextAsync($"{cycles * 5}/0");
        if (counters.Opened != 1)
            throw new InvalidOperationException($"Unexpected circuit count {counters.Opened}.");
        Console.WriteLine($"Navigation: {cycles} cycles, 1 circuit, {cycles * 5} references, 0 alive.");
    }

    private static async Task SampleBrowserAsync(ICDPSession session, IJSHandle references, int cycles)
    {
        await session.SendAsync("HeapProfiler.collectGarbage");
        var dom = await session.SendAsync("Memory.getDOMCounters");
        var heap = await session.SendAsync("Runtime.getHeapUsage");
        var globals = await session.SendAsync("Runtime.evaluate", new Dictionary<string, object>
        {
            ["includeCommandLineAPI"] = true,
            ["returnByValue"] = true,
            ["expression"] = "[window,document].map(el => Object.values(getEventListeners(el)).flat().length)"
        });
        int watched = await references.EvaluateAsync<int>("refs => refs.length");
        if (watched != 20)
            throw new InvalidOperationException($"Expected 20 observed nodes, found {watched}.");
        int retained = await references.EvaluateAsync<int>("refs => refs.filter(ref => ref.deref()).length");
        Console.WriteLine($"cycles={cycles} heap={heap?.GetProperty("usedSize")} dom={dom} global={globals?.GetProperty("result").GetProperty("value")} retained={retained}");
        if (retained != 0)
            throw new InvalidOperationException($"Found {retained} retained nodes after navigation.");
    }
}
