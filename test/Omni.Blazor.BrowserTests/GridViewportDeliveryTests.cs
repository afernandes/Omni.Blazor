using Microsoft.Playwright;
using Xunit;

namespace Omni.Blazor.BrowserTests;

public sealed class GridViewportDeliveryTests(ITestOutputHelper output)
{
    private static async Task ExerciseAsync(Func<IPage, string, Task> exercise)
    {
        string engine = Environment.GetEnvironmentVariable("OMNI_BROWSER_ENGINE") ?? "chromium";
        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Omni.Blazor.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright[engine].LaunchAsync();
        var page = await browser.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);
        await page.RouteAsync("http://omni-tests.local/**", async route =>
        {
            string name = new Uri(route.Request.Url).AbsolutePath.TrimStart('/');
            if (name is "omni-data.js" or "omni-module.js" or "omni-html-sanitizer.js")
            {
                var path = Path.Combine(root.FullName, "src/Omni.Blazor/wwwroot/js/modules", name);
                await route.FulfillAsync(new() { ContentType = "text/javascript", Body = await File.ReadAllTextAsync(path) });
                return;
            }
            await route.FulfillAsync(new() { ContentType = "text/html", Body = "<!doctype html><main></main>" });
        });
        await page.GotoAsync("http://omni-tests.local/");
        await exercise(page, engine);
        Assert.Empty(errors);
    }

    [Fact]
    public Task GridViewportChanged_SlowReceiver_CoalescesToLatestPosition()
        => ExerciseAsync(async (page, engine) =>
        {
            var values = await page.EvaluateAsync<double[][]>("""
                async () => {
                    const module = await import('/omni-data.js');
                    const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
                    const samples = [];
                    for (let run = 0; run < 10; run++) {
                        const host = document.createElement('div');
                        host.dataset.windowColumns = 'true';
                        host.style.cssText = 'width:300px;overflow:auto';
                        host.innerHTML = '<div style="width:8000px;height:20px"></div>';
                        document.querySelector('main').append(host);
                        let release, start, latency, last, calls = 0;
                        const receiver = { invokeMethodAsync(method, generation, left, width) {
                            calls++;
                            last = left;
                            if (left === 3000 && width === 330) latency = performance.now() - start;
                            return calls === 1 ? new Promise(resolve => release = resolve) : Promise.resolve();
                        }};
                        module.invoke('gridObserveViewport', [host, receiver, 7, true]);
                        await frame();
                        for (let i = 1; i <= 30; i++) {
                            start = performance.now();
                            host.style.width = (300 + i) + 'px';
                            host.scrollLeft = i * 100;
                            host.dispatchEvent(new Event('scroll'));
                            await frame();
                        }
                        release();
                        await frame();
                        await frame();
                        samples.push([calls, last, latency ?? -1]);
                        module.invoke('gridDetachViewport', [host]);
                        host.remove();
                    }
                    return samples;
                }
                """);
            var times = values.Select(row => row[2]).Order().ToArray();
            output.WriteLine($"Burst ({engine}) calls={values.Sum(row => row[0])} medianMs={(times[4] + times[5]) / 2:F2} maxMs={times[^1]:F2}");
            Assert.All(values, row =>
            {
                Assert.Equal(3000, row[1]);
                Assert.True(row[2] >= 0);
                Assert.Equal(2, row[0]);
            });
        });

    [Fact]
    public Task GridViewportChanged_FailedDelivery_RetriesOnlyLatestAttachedMeasurement()
        => ExerciseAsync(async (page, engine) =>
        {
            var counts = await page.EvaluateAsync<int[]>("""
                async () => {
                    const module = await import('/omni-data.js');
                    const frame = () => new Promise(resolve => requestAnimationFrame(resolve));
                    const results = [];
                    for (const mode of ['recover', 'permanent', 'late', 'detach']) {
                        const host = document.createElement('div');
                        host.dataset.windowColumns = 'true';
                        host.style.cssText = 'width:300px;overflow:auto';
                        host.innerHTML = '<div style="width:8000px;height:20px"></div>';
                        document.querySelector('main').append(host);
                        const calls = [];
                        let rejectFirst;
                        const receiver = { invokeMethodAsync(method, generation, left) {
                            if (method !== 'GridViewportChanged' || generation !== 7) throw Error(method);
                            calls.push(left);
                            if (mode === 'permanent') return Promise.reject(Error('offline'));
                            if (calls.length === 1) return new Promise((_, reject) => rejectFirst = reject);
                            return Promise.resolve();
                        }};
                        module.invoke('gridObserveViewport', [host, receiver, 7, true]);
                        await frame();
                        if (mode === 'late') {
                            host.scrollLeft = 5200;
                            host.dispatchEvent(new Event('scroll'));
                            await frame();
                        }
                        if (mode === 'detach') module.invoke('gridDetachViewport', [host]);
                        if (rejectFirst) rejectFirst(Error('offline'));
                        await frame();
                        await frame();
                        await frame();
                        results.push(calls.length);
                        host.dispatchEvent(new Event('scroll'));
                        await frame();
                        await frame();
                        await frame();
                        results.push(calls.length);
                        module.invoke('gridDetachViewport', [host]);
                        host.remove();
                    }
                    return results;
                }
                """);
            output.WriteLine($"Viewport deliveries ({engine}) {string.Join(", ", counts)}");
            Assert.Equal([2, 2, 2, 4, 2, 2, 1, 1], counts);
        });
}
