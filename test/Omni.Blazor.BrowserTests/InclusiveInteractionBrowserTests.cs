using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class InclusiveInteractionBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task Showcase_VisibleHeadingsAndBadges_ProvideTextContrast(string theme)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/alert");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
        await page.EvaluateAsync("async () => { await document.fonts.ready; }");
        foreach (var selector in new[] { ".sc-aside .sc-cat-name", ".sc-aside .omni-panel-menu-count.omni-meta-accent", ".omni-section-title" })
        {
            var item = page.Locator(selector).First;
            await item.ScrollIntoViewIfNeededAsync();
            await Assertions.Expect(item).ToBeVisibleAsync();
            Assert.DoesNotContain((await item.RunAxe()).Violations, v => v.Id == "color-contrast");
        }
    }

    [Fact]
    public async Task Dialog_KeyboardDismissal_ReturnsFocusToTrigger()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "Modal pequeno (320px)" });
        await trigger.PressAsync("Enter");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Compacto", Exact = true });
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        await Assertions.Expect(dialog.Locator(":focus")).ToHaveCountAsync(1);
        await page.Keyboard.PressAsync("Shift+Tab");
        await Assertions.Expect(dialog.Locator(":focus")).ToHaveCountAsync(1);
        Assert.DoesNotContain((await dialog.RunAxe()).Violations, v => v.Id == "aria-dialog-name");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        await Assertions.Expect(trigger).ToBeFocusedAsync();
    }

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
