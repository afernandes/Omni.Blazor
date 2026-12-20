using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.Interactions;

internal sealed class NavigationProbe
{
    internal int Cancelled { get; set; }
    internal int Accepted { get; set; }
    internal List<WeakReference> References { get; } = [];

    internal static async Task RunAsync(IBrowser browser, string url, CircuitCounters counters, bool prolonged, string? snapshots, bool phases)
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(url + "/audit/end");
        var cdp = browser.BrowserType.Name == "chromium" ? await context.NewCDPSessionAsync(page) : null;
        await using var tracked = await page.EvaluateHandleAsync("() => []");
        if (snapshots is not null && cdp is not null)
        {
            Directory.CreateDirectory(snapshots);
            await cdp.SendAsync("HeapProfiler.enable");
        }
        int cycles = phases ? 20 : cdp is null ? 25 : prolonged ? 500 : 100;
        for (int i = 0; i < cycles; i++)
        {
            await page.Locator("a[href='/audit/edit']").ClickAsync();
            var editor = page.Locator("tbody button").Filter(new() { HasText = "Editar" });
            if (phases && i >= 17)
            {
                await Expect(editor).ToBeVisibleAsync();
                await CaptureAsync(cdp!, snapshots!, $"{i + 1}-edit");
            }
            await editor.ClickAsync();
            await Expect(page.Locator("input[name=Name]")).ToHaveValueAsync("Ana");
            if (phases && i >= 17) await CaptureAsync(cdp!, snapshots!, $"{i + 1}-modal");
            if (cdp is not null)
                await tracked.EvaluateAsync("refs => refs.push(new WeakRef(document.querySelector('input[name=Name]')))");
            // The modal blocks pointer interaction with the navigation bar.
            await page.EvaluateAsync("() => Blazor.navigateTo('/audit/list')");
            await Expect(page.Locator(".omni-overlay-backdrop")).ToHaveCountAsync(0);
            await Expect(page.Locator("#typing input")).ToBeVisibleAsync();
            if (phases && i >= 17) await CaptureAsync(cdp!, snapshots!, $"{i + 1}-list");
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
                    if (snapshots is not null && (i + 1) is 100 or 300 or 500)
                        await CaptureAsync(cdp, snapshots, $"{i + 1}");
                }
            }
        }

        if (cdp is null)
            await page.Locator("a[href='/audit/end']").ClickAsync();
        else
            await cdp.DetachAsync();
        await page.Locator("#collect").ClickAsync();
        await Expect(page.Locator("#result")).ToHaveTextAsync($"{cycles * 5}/0");
        if (!prolonged)
            await CheckPendingAsync(page, cycles * 5);
        if (counters.Opened != 1)
            throw new InvalidOperationException($"Unexpected circuit count {counters.Opened}.");
        Console.WriteLine($"Navigation: {cycles} cycles, 1 circuit, {cycles * 5} references, 0 alive.");
    }

    private static async Task CheckPendingAsync(IPage page, int previous)
    {
        const int rounds = 10;
        for (var i = 0; i < rounds; i++)
        {
            await page.EvaluateAsync("() => Blazor.navigateTo('/audit/pending')");
            await page.Locator("#start-validation").ClickAsync();
            await page.Locator("#pending").WaitForAsync();
            await page.EvaluateAsync("() => Blazor.navigateTo('/audit/end')");
            await page.Locator("#collect").WaitForAsync();
        }

        await page.Locator("#collect").ClickAsync();
        await Expect(page.Locator("#cancelled")).ToHaveTextAsync(rounds.ToString());
        await Expect(page.Locator("#accepted")).ToHaveTextAsync("0");
        await Expect(page.Locator("#result")).ToHaveTextAsync($"{previous + rounds}/0");
        Console.WriteLine($"Navigation: {rounds} pending validations cancelled, 0 accepted, 0 screens retained.");
    }

    internal static async Task IsolateAsync(IBrowser browser, string url, string directory)
    {
        Directory.CreateDirectory(directory);
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        var session = await context.NewCDPSessionAsync(page);
        await session.SendAsync("HeapProfiler.enable");
        foreach (var scenario in new[] { "control", "hidden", "text", "icon", "plain", "grid", "search", "editor", "list" })
        {
            await page.GotoAsync($"{url}/isolate/{scenario}");
            var section = page.Locator($"[data-case='{scenario}']");
            var toggle = page.Locator("#toggle");
            for (var i = 1; i <= 12; i++)
            {
                await toggle.ClickAsync();
                await Expect(section).ToHaveAttributeAsync("data-visible", "True");
                await toggle.ClickAsync();
                await Expect(section).ToHaveAttributeAsync("data-visible", "False");
                if (i is 2 or 12) await CaptureAsync(session, directory, $"{scenario}-{i}");
            }
            if (scenario == "grid")
            {
                await toggle.ClickAsync();
                await Expect(section).ToHaveAttributeAsync("data-visible", "True");
                await section.EvaluateAsync("el => { window.gridCopy = el.cloneNode(true); }");
                await toggle.ClickAsync();
                await Expect(section).ToHaveAttributeAsync("data-visible", "False");
                foreach (var mode in new[] { "clone", "unstyled" })
                {
                    if (mode == "unstyled")
                        await page.EvaluateAsync("() => { for (const sheet of document.styleSheets) sheet.disabled = true; }");
                    for (var i = 1; i <= 12; i++)
                    {
                        await page.EvaluateAsync("""
                            async () => {
                                const el = document.body.appendChild(window.gridCopy.cloneNode(true));
                                await new Promise(requestAnimationFrame);
                                el.getBoundingClientRect();
                                el.remove();
                            }
                            """);
                        if (i is 2 or 12) await CaptureAsync(session, directory, $"{mode}-{i}");
                    }
                }
            }
            Console.WriteLine($"Captured {scenario}");
        }
        // No Blazor runtime, library styles or interop on this document.
        await page.GotoAsync("about:blank");
        await page.SetContentAsync("<!doctype html><body></body>");
        foreach (var tag in new[] { "tbody", "thead", "tfoot" })
        {
            for (var i = 1; i <= 12; i++)
            {
                await page.EvaluateAsync("""
                    tag => {
                        const table = document.body.appendChild(document.createElement('table'));
                        table.appendChild(document.createElement(tag));
                        table.getBoundingClientRect();
                        table.remove();
                    }
                    """, tag);
                if (i is 2 or 12) await CaptureAsync(session, directory, $"{tag}-{i}");
            }
        }
        await session.DetachAsync();
    }

    private static async Task CaptureAsync(ICDPSession session, string directory, string cycle)
    {
        var path = Path.Combine(directory, $"navigation-{cycle}.heapsnapshot");
        var chunks = new System.Text.StringBuilder();
        void Collect(object? sender, CDPEvent message)
        {
            if (message.Method == "HeapProfiler.addHeapSnapshotChunk" && message.Params is { } data)
                chunks.Append(data.GetProperty("chunk").GetString());
        }

        session.AnyEvent += Collect;
        try
        {
            await session.SendAsync("HeapProfiler.takeHeapSnapshot");
        }
        finally
        {
            session.AnyEvent -= Collect;
        }

        if (chunks.Length == 0) throw new InvalidOperationException("Empty heap snapshot.");
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await using var writer = new StreamWriter(output);
        await writer.WriteAsync(chunks);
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
