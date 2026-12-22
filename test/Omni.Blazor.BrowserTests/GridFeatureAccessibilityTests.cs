using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class GridFeatureAccessibilityTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("datagrid")]
    [InlineData("entity-picker")]
    [InlineData("pivot")]
    public async Task Keyboard_InteractiveGridTools_ExposeNamesAndRoles(string route)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        if (route == "datagrid")
        {
            var grid = page.GetByTestId("grid-forecast");
            // Server markup can appear before the viewport observer has measured the grid.
            await grid.Locator(".omni-grid-scroller").ScrollIntoViewIfNeededAsync();
            await page.WaitForFunctionAsync("""
                () => document.querySelector('[data-testid=grid-forecast] .omni-grid-scroller')
                    ?.style.getPropertyValue('--omni-grid-head-size')
                """);
            await page.EvaluateAsync("document.documentElement.style.fontSize = '20px'");
            await Expect(grid.Locator("[data-grid-rem]")).ToHaveCSSAsync("width", "20px");
            await Expect(grid.Locator("col[id]").Nth(2)).ToHaveAttributeAsync("style",
                new System.Text.RegularExpressions.Regex(@"width:\s*125px"));
            await page.EvaluateAsync("document.documentElement.style.fontSize = '16px'");
            await Expect(grid.Locator("col[id]").Nth(2)).ToHaveAttributeAsync("style",
                new System.Text.RegularExpressions.Regex(@"width:\s*100px"));
            await Expect(grid.Locator(".omni-select[aria-label]:not([role])")).ToHaveCountAsync(0);
            await Expect(grid.Locator(".omni-grid-views .omni-select-trigger[aria-label]")).ToHaveCountAsync(2);
            await AuditAsync(grid);
            var menu = grid.Locator("th .omni-popover-trigger button").First;
            await BrowserFixture.PositionControlAsync(menu);
            await menu.PressAsync("Enter");
            var descending = grid.GetByRole(AriaRole.Menuitem).Nth(1);
            await Expect(descending).ToBeVisibleAsync();
            Assert.True(await descending.EvaluateAsync<bool>("item => !!item.closest('[data-tvs-pos-init]')"));
            await Expect(grid.Locator("th .omni-popover:popover-open")).ToHaveCountAsync(1);
            await descending.HoverAsync();
            Assert.True(await descending.EvaluateAsync<bool>("""
                item => {
                    const rect = item.getBoundingClientRect();
                    return item.contains(document.elementFromPoint(rect.x + rect.width / 2, rect.y + rect.height / 2));
                }
                """));
            await descending.ClickAsync(new() { Timeout = 5000 });
            await Expect(grid.Locator("tbody tr").First).ToContainTextAsync("Leite");
            await Expect(descending).ToHaveCountAsync(0);
            var settings = grid.Locator(".omni-grid-colmenu-wrap button").First;
            await settings.PressAsync("Enter");
            await Expect(settings).ToHaveAttributeAsync("aria-expanded", "true");
            var move = grid.Locator(".omni-grid-colmenu-item").Filter(new() { HasText = "Código" }).Locator("button").Nth(1);
            await move.PressAsync("Enter");
            await Expect(grid.Locator("th[aria-colindex='1']").First).ToContainTextAsync("Referência");
            await Expect(move).ToBeFocusedAsync();
        }
        else if (route == "entity-picker")
        {
            var picker = page.GetByTestId("entity-picker-multiple");
            await AuditAsync(picker);
            var trigger = picker.Locator(".omni-entity-picker-trigger");
            await trigger.PressAsync("Enter");
            var panel = page.Locator(".omni-entity-picker-panel");
            await Expect(panel).ToBeVisibleAsync();
            await AuditAsync(panel);
            var checkbox = panel.Locator("tbody input[type=checkbox]").First;
            await checkbox.PressAsync("Space");
            await Expect(checkbox).ToBeCheckedAsync();
            await checkbox.PressAsync("Escape");
            await Expect(panel).ToHaveCountAsync(0);
            await Expect(trigger).ToBeFocusedAsync();
        }
        else
        {
            var config = page.Locator(".omni-pivot-config").First;
            await config.Locator("summary").PressAsync("Enter");
            await Expect(config.Locator(".omni-pivot-fields")).ToBeVisibleAsync();
            var pivot = config.Locator("..");
            await AuditAsync(pivot);
            var save = config.Locator(".omni-pivot-save");
            await BrowserFixture.PositionControlAsync(save);
            await save.PressAsync("Enter");
            await Expect(config.Locator("[role=status]").Last).ToHaveTextAsync("Visualização salva");
            var axes = config.Locator(".omni-pivot-move");
            await Expect(axes.First).ToBeDisabledAsync();
            await axes.Nth(1).PressAsync("Enter");
            await Expect(axes.First).ToBeEnabledAsync();
            await axes.First.PressAsync("Enter");
            await Expect(axes.Nth(1)).ToBeDisabledAsync();
            await Expect(pivot.Locator(".omni-pivot-corner").First).ToHaveTextAsync("Ano");
            await config.Locator("[data-axis=columns] span").DragToAsync(config.Locator("[data-axis=rows]"));
            await Expect(config.Locator("[data-axis=rows] span")).ToHaveCountAsync(2);
            var restore = config.Locator(".omni-pivot-load");
            await BrowserFixture.PositionControlAsync(restore);
            await restore.PressAsync("Enter");
            await Expect(config.Locator("[role=status]").Last).ToHaveTextAsync("Visualização aplicada");
            await Expect(config.Locator("[data-axis=rows] span")).ToHaveCountAsync(1);
            await Expect(config.Locator("[data-axis=rows] span")).ToHaveTextAsync("Categoria");
            await Expect(config.Locator("[data-axis=columns] span")).ToHaveTextAsync("Ano");
            await config.Locator(".omni-pivot-filter-axis").PressAsync("Enter");
            await Expect(config.Locator("[data-axis=filters] span[draggable=true]")).ToHaveTextAsync("Ano");
            await AuditAsync(pivot);
            await config.Locator(".omni-pivot-reset").PressAsync("Enter");
            await Expect(config.Locator("[data-axis=columns] span")).ToHaveTextAsync("Ano");
            await AuditAsync(pivot);
        }
    }

    private static async Task AuditAsync(ILocator scope)
    {
        var report = await scope.RunAxe();
        Assert.True(report.Violations is null || !report.Violations.Any(),
            string.Join(Environment.NewLine, report.Violations?.SelectMany(v =>
                v.Nodes.Take(2).Select(n => $"{v.Id} {n.Html}")) ?? []));
    }

    [Fact]
    public async Task GridCatalog_NarrowViewport_ExpandsGroupsAndClosesDrawer()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(360, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var catalog = page.GetByTestId("grid-catalog");
        var groups = catalog.Locator(".omni-grid-group-toggle");
        await Expect(groups).ToHaveCountAsync(2);
        await BrowserFixture.PositionControlAsync(groups.First);
        await groups.First.ClickAsync();
        await Expect(groups).ToHaveCountAsync(4);
        await BrowserFixture.PositionControlAsync(groups.Nth(1));
        await groups.Nth(1).ClickAsync();
        await Expect(catalog.Locator("tbody")).ToContainTextAsync("Café");
        await catalog.Locator(".omni-grid-settings-button").ClickAsync();
        var panel = catalog.Locator(".omni-grid-settings");
        await Expect(panel).ToBeVisibleAsync();
        await AuditAsync(panel);
        await Expect(panel).ToBeInViewportAsync();
        Assert.True(await panel.EvaluateAsync<bool>("element => element.scrollWidth <= element.clientWidth + 1"));
        await panel.Locator("button").First.ClickAsync();
        await Expect(panel).ToHaveCountAsync(0);
        await catalog.Locator(".omni-grid-builder summary").ClickAsync();
        await AuditAsync(catalog.Locator(".omni-grid-builder"));
    }

    [Fact]
    public async Task ExportPdfAsync_PagedReport_DownloadsNamedDocument()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var report = page.GetByTestId("grid-report");
        await Expect(report.Locator("tbody tr")).ToHaveCountAsync(5);
        var download = await page.RunAndWaitForDownloadAsync(() =>
            report.GetByRole(AriaRole.Button, new() { Name = "Baixar relatório PDF" }).ClickAsync());
        Assert.Equal("vendas.pdf", download.SuggestedFilename);
        await using var stream = await download.CreateReadStreamAsync();
        using var reader = new StreamReader(stream);
        var pdf = await reader.ReadToEndAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.StartsWith("%PDF-", pdf);
        Assert.Contains(Convert.ToHexString("505,00"u8), pdf);
        Assert.EndsWith("%%EOF", pdf.TrimEnd());
    }
}
