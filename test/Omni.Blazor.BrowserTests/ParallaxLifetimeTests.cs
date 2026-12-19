using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

public sealed class ParallaxLifetimeTests
{
    [Fact]
    public async Task Dispose_QueuedIntersection_UpdatesOnlyLiveScenes()
    {
        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Omni.Blazor.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        using var playwright = await Playwright.CreateAsync();
        var engine = Environment.GetEnvironmentVariable("OMNI_BROWSER_ENGINE") ?? "chromium";
        await using var browser = await playwright[engine].LaunchAsync();
        var page = await browser.NewPageAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await page.RouteAsync("http://omni-tests.local/**", async route =>
        {
            var name = new Uri(route.Request.Url).AbsolutePath.TrimStart('/');
            if (name is "omni-display.js" or "omni-module.js")
                await route.FulfillAsync(new()
                {
                    ContentType = "text/javascript",
                    Path = Path.Combine(root.FullName, "src/Omni.Blazor/wwwroot/js/modules", name)
                });
            else
                await route.FulfillAsync(new() { ContentType = "text/html", Body = "<!doctype html><body>" });
        });
        await page.GotoAsync("http://omni-tests.local/");
        var progress = await page.EvaluateAsync<string[]>(
            """
            async () => {
                let deliver;
                window.IntersectionObserver = class {
                    constructor(callback) { deliver = callback; }
                    observe() {}
                    unobserve() {}
                    disconnect() {}
                };
                const { invoke } = await import('/omni-display.js');
                const create = () => document.body.appendChild(document.createElement('div'));
                const removed = create(), live = create();
                const first = invoke('parallax.create', [removed, { native: false }]);
                const second = invoke('parallax.create', [live, { native: false }]);
                const entries = [removed, live].map(target => ({ target, isIntersecting: true }));
                first.dispose();
                removed.remove();
                deliver(entries);
                await new Promise(requestAnimationFrame);
                second.dispose();
                return [removed, live].map(el => el.style.getPropertyValue('--omni-parallax-progress'));
            }
            """);
        Assert.Empty(progress[0]);
        Assert.NotEmpty(progress[1]);
    }
}
