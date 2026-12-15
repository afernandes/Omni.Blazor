using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

public sealed class ThemeTokenBrowserTests
{
    private static async Task VerifyAsync(Func<IPage, Task> verify)
    {
        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Omni.Blazor.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        using var playwright = await Playwright.CreateAsync();
        var engine = Environment.GetEnvironmentVariable("OMNI_BROWSER_ENGINE") ?? "chromium";
        await using var browser = await playwright[engine].LaunchAsync();
        var page = await browser.NewPageAsync();
        await page.SetContentAsync("""
            <!doctype html><html data-accent="blue"><body>
            <main><button class="omni-btn omni-btn-primary omni-btn-md">Save</button>
            <input class="omni-input"><section class="omni-card">Card</section></main>
            <button class="omni-btn omni-btn-primary" id="outside">Outside</button></body></html>
            """);
        await page.AddStyleTagAsync(new() { Path = Path.Combine(root.FullName, "src/Omni.Blazor/wwwroot/css/omni.css") });
        await verify(page);
    }

    [Fact]
    public Task Tokens_NestedOverrides_ResolveComponentThenSemanticWithoutLeaking()
        => VerifyAsync(async page =>
        {
            var main = page.Locator("main");
            var button = main.Locator("button");
            await main.EvaluateAsync("e => e.style.setProperty('--omni-accent', '#123456')");
            await Assertions.Expect(button).ToHaveCSSAsync("background-color", "rgb(18, 52, 86)");
            await main.EvaluateAsync("e => e.style.setProperty('--omni-button-primary', '#112233')");
            await Assertions.Expect(button).ToHaveCSSAsync("background-color", "rgb(17, 34, 51)");
            await Assertions.Expect(page.Locator("#outside")).ToHaveCSSAsync("background-color", "rgb(37, 99, 235)");
        });
}
