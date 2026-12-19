using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.Interactions;

internal sealed class NavigationProbe
{
    internal List<WeakReference> References { get; } = [];

    internal static async Task RunAsync(IBrowser browser, string url, CircuitCounters counters)
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(url + "/audit/end");
        const int cycles = 25;
        for (int i = 0; i < cycles; i++)
        {
            await page.Locator("a[href='/audit/edit']").ClickAsync();
            await page.Locator("tbody button").Filter(new() { HasText = "Editar" }).ClickAsync();
            await Expect(page.Locator("input[name=Name]")).ToHaveValueAsync("Ana");
            // The modal blocks pointer interaction with the navigation bar.
            await page.EvaluateAsync("() => Blazor.navigateTo('/audit/list')");
            await Expect(page.Locator(".omni-overlay-backdrop")).ToHaveCountAsync(0);
            await Expect(page.Locator("#typing input")).ToBeVisibleAsync();
        }

        await page.Locator("a[href='/audit/end']").ClickAsync();
        await page.Locator("#collect").ClickAsync();
        await Expect(page.Locator("#result")).ToHaveTextAsync($"{cycles * 5}/0");
        if (counters.Opened != 1)
            throw new InvalidOperationException($"Unexpected circuit count {counters.Opened}.");
        Console.WriteLine($"Navigation: {cycles} cycles, 1 circuit, {cycles * 5} references, 0 alive.");
    }
}
