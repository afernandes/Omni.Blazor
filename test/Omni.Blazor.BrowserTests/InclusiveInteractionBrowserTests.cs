using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class InclusiveInteractionBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("tabs", ".omni-tabs [role=tablist]", "[role=tab]")]
    [InlineData("slider-rating", ".omni-rating[role=slider]", null)]
    [InlineData("splitter", ".omni-splitter [role=separator]", null)]
    [InlineData("progress-circular", ".omni-progress-circular[role=progressbar]", null)]
    public async Task Showcase_CompactRtlWithReducedMotion_ExposesAccessibleControls(
        string route, string selector, string? child)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(320, 640);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce, ForcedColors = ForcedColors.Active });
        await page.EvaluateAsync("() => { document.documentElement.dir = 'rtl'; document.documentElement.dataset.density = 'compact'; }");
        await page.EvaluateAsync("async () => { await document.fonts.ready; await new Promise(requestAnimationFrame); }");
        var group = page.Locator(selector).First;
        var control = child is null ? group : group.Locator(child).First;
        await Assertions.Expect(control).ToBeVisibleAsync();
        if (route != "progress-circular")
        {
            await control.FocusAsync();
            await Assertions.Expect(control).ToBeFocusedAsync();
            await Assertions.Expect(control).ToBeInViewportAsync();
        }
        var result = await group.RunAxe();
        Assert.Empty(result.Violations.Select(v => v.Id));
    }
}
