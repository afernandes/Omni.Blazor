using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class InclusiveInteractionBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("cadastros/categorias", ".omni-btn-icon")]
    [InlineData("showcase/buttons", ".omni-btn-icon")]
    [InlineData("showcase/card", ".omni-btn")]
    [InlineData("showcase/context-menu", ".omni-btn-icon")]
    [InlineData("showcase/fab", ".omni-fab")]
    [InlineData("showcase/gantt", ".omni-gantt-chevron")]
    [InlineData("showcase/gantt-form", ".omni-gantt-chevron")]
    [InlineData("showcase/loading", ".omni-btn-icon")]
    [InlineData("showcase/pagination", ".omni-btn-icon")]
    [InlineData("showcase/panel-menu", "button[aria-haspopup=menu]")]
    [InlineData("showcase/pivot", ".omni-pivot-toggle")]
    [InlineData("showcase/split-toggle-button", ".omni-toggle-btn-icon")]
    [InlineData("showcase/stepper", "button.omni-stepper-bubble")]
    [InlineData("showcase/tooltip", ".omni-btn-icon")]
    [InlineData("showcase/tree", ".omni-tree-check")]
    public async Task Showcase_IconActions_ExposeAccessibleNames(string path, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/{path}");
        // These checks inspect the rendered document without moving keyboard focus.
        await page.Locator("h1").First.WaitForAsync();
        await page.Locator(selector).First.WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.EvaluateAsync("async () => { await document.fonts.ready; }");
        var audit = await page.Locator("body").RunAxe();
        Assert.DoesNotContain(audit.Violations, v => v.Id == "button-name");
        if (path == "showcase/tree")
            Assert.DoesNotContain(audit.Violations, v => v.Id is "aria-required-parent" or "aria-required-children");
    }

    [Theory]
    [InlineData("avatar-group", ".omni-avatar")]
    [InlineData("stat", ".omni-stat-label")]
    [InlineData("gantt", ".omni-gantt-hcell-text")]
    public async Task Showcase_SecondaryText_HasContrastInBothThemes(string path, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{path}");
        await page.Locator("h1").First.WaitForAsync();
        var item = page.Locator(selector).First;
        await item.ScrollIntoViewIfNeededAsync();
        await Assertions.Expect(item).ToBeVisibleAsync();
        await page.EvaluateAsync("async () => { await document.fonts.ready; }");
        foreach (var theme in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
            Assert.DoesNotContain((await item.RunAxe()).Violations, v => v.Id == "color-contrast");
        }
    }

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task Showcase_VisibleHeadingsAndBadges_ProvideTextContrast(string theme)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/alert");
        await page.Locator("h1").First.WaitForAsync();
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
