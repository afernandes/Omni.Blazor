using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class AdvancedControlAccessibilityBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task SchedulerForm_WeekendHeader_MeetsContrastInBothThemes()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/scheduler-form");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByTestId("scheduler-form-interactive").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.AddStyleTagAsync(new() { Content = "* { transition: none !important }" });
        await page.Locator(".omni-scheduler-nav-views [role=tab]").Nth(1).ClickAsync();
        await Expect(page.Locator(".omni-scheduler-tv-dayhead.omni-weekend .omni-scheduler-tv-dow")).ToHaveCountAsync(2);

        foreach (var mode in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("mode => document.documentElement.dataset.theme = mode", mode);
            var report = await page.RunAxe();
            Assert.True(!report.Violations.Any(),
                $"scheduler-form/week/{mode} " + string.Join(", ", report.Violations.SelectMany(v =>
                    v.Nodes.Select(node => $"{v.Id} {node.Target.Selector}"))));
        }
    }

    [Fact]
    public async Task Tree_ArrowThenTab_LeavesTheTreeOnFirstTab()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var tree = page.Locator(".omni-section-demo [role=tree]").First;
        var items = tree.Locator("[role=treeitem]");
        await items.First.PressAsync("ArrowDown");
        await Expect(items.Nth(1)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Tab");
        await Expect(tree.Locator(":focus")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Tree_CheckboxSpace_ChangesOnlyTheFocusedBranch()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var boxes = page.Locator("button.omni-tree-check");
        await Expect(boxes.Last).ToHaveAttributeAsync("aria-checked", "false");
        await Expect(boxes.First).ToHaveAttributeAsync("aria-checked", "false");
        await boxes.Last.PressAsync("Space");
        await Expect(boxes.Last).ToHaveAttributeAsync("aria-checked", "true");
        await Expect(boxes.First).ToHaveAttributeAsync("aria-checked", "false");
    }

    [Fact]
    public async Task TreeGrid_ToggleBranch_CountsHeaderAndVisibleRows()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.Locator("table[role=treegrid]").First;
        var toggle = grid.Locator("button[aria-expanded]").First;
        await Expect(toggle).ToBeVisibleAsync();
        var previous = await toggle.GetAttributeAsync("aria-expanded");
        await toggle.ClickAsync();
        await Expect(toggle).Not.ToHaveAttributeAsync("aria-expanded", previous!);
        await Expect(grid).ToHaveAttributeAsync("aria-rowcount", (await grid.Locator("tr").CountAsync()).ToString());
    }

    [Theory]
    [InlineData("tree", ".omni-section-demo")]
    [InlineData("scheduler", ".omni-scheduler-nav")]
    [InlineData("scheduler-form", ".omni-scheduler-nav")]
    public async Task Navigation_NarrowViewport_DoesNotClipContent(string route, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.SetViewportSizeAsync(360, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var blocks = page.Locator(selector);
        await Expect(blocks.First).ToBeVisibleAsync();
        // On a narrow screen the showcase drawer can still be collapsing after
        // navigation focus. Wait for usable geometry instead of sampling that frame.
        await page.WaitForFunctionAsync("""
            selector => {
                const blocks = [...document.querySelectorAll(selector)];
                return blocks.length > 0 && blocks.every(x =>
                    x.clientWidth > 0 && x.scrollWidth <= x.clientWidth + 1);
            }
            """, selector, new() { Timeout = 5000 });
        if (route == "scheduler-form")
        {
            var firstHour = page.Locator(".omni-scheduler-tv-slotlabel").First;
            await Expect(firstHour).ToBeVisibleAsync();
            Assert.True(await firstHour.EvaluateAsync<bool>(
                "el => el.getBoundingClientRect().top >= el.parentElement.getBoundingClientRect().top"));
        }
    }

    [Fact]
    public async Task Chart_ResizeAndChangeTheme_KeepsTicksInsideSvgAndDataAccessible()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/chart");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var charts = page.Locator(".omni-section-demo .omni-chart");
        await Expect(charts.First.Locator(".omni-chart-tick").First).ToBeVisibleAsync();
        foreach (var (width, mode) in new[] { (360, "light"), (1280, "dark") })
        {
            await page.SetViewportSizeAsync(width, 800);
            await page.EvaluateAsync("mode => document.documentElement.dataset.theme = mode", mode);
            await page.WaitForFunctionAsync("""
                () => [...document.querySelectorAll('.omni-section-demo .omni-chart-svg')].every(svg => {
                    const box = svg.getBoundingClientRect();
                    return Math.abs(svg.viewBox.baseVal.width - box.width) < 2 &&
                        [...svg.querySelectorAll('.omni-chart-tick')].every(tick => {
                            const rect = tick.getBoundingClientRect();
                            return rect.left >= box.left - 1 && rect.right <= box.right + 1;
                        });
                })
                """, null, new() { Timeout = 8000 });
        }

        foreach (var scheme in new[] { "Palette", "Accent", "Pastel", "Semantic" })
            await Expect(page.GetByRole(AriaRole.Img, new() { Name = $"Categorias A a D · {scheme}" })).ToHaveCountAsync(1);

        var chart = charts.Nth(1);
        var name = await chart.Locator("caption").First.TextContentAsync();
        Assert.False(string.IsNullOrWhiteSpace(name));
        await Expect(chart.Locator("svg[role=img]")).ToHaveAttributeAsync("aria-label", name!);
        await chart.Locator("summary").PressAsync("Enter");
        await Expect(chart.Locator("table").First).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("pivot")]
    [InlineData("spreadsheet")]
    [InlineData("html-editor")]
    [InlineData("diagram")]
    [InlineData("kanban")]
    [InlineData("kanban-form")]
    [InlineData("report-viewer")]
    [InlineData("select")]
    [InlineData("tree")]
    [InlineData("tree-grid")]
    [InlineData("upload")]
    [InlineData("scheduler")]
    [InlineData("scheduler-form")]
    [InlineData("recurrence-editor")]
    [InlineData("chart")]
    [InlineData("datagrid")]
    [InlineData("selection-extras")]
    [InlineData("entity-picker")]
    [InlineData("masked")]
    public async Task Showcase_AdvancedControls_HasNamedLandmarksAndAccessibleStructure(string route)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.Locator(".omni-section-demo").First).ToBeVisibleAsync();
        await Expect(page.Locator(".omni-grid[aria-busy=true]")).ToHaveCountAsync(0);
        var menus = page.Locator("nav.omni-panel-menu");
        await Expect(menus.First).ToBeAttachedAsync();
        var labels = await menus.EvaluateAllAsync<string[]>("items => items.map(x => x.getAttribute('aria-label') || '')");
        Assert.All(labels, label => Assert.False(string.IsNullOrWhiteSpace(label)));
        Assert.Equal(labels.Length, labels.Distinct().Count());

        await page.AddStyleTagAsync(new() { Content = "* { transition: none !important }" });
        foreach (var mode in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("mode => document.documentElement.dataset.theme = mode", mode);
            var report = await page.RunAxe();
            Assert.True(!report.Violations.Any(),
                $"{route}/{mode} " + string.Join(", ", report.Violations.Select(v => v.Id)));
        }
    }
}
