using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class GridHeaderBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Sort_KeyboardAndShift_UpdatesRowsAndPrimaryDirection()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var grid = page.GetByTestId("datagrid-keyboard-navigation").Locator("table").First;
        var headers = grid.Locator("thead th.omni-grid-th-sort");
        var first = headers.First;
        var sort = first.GetByRole(AriaRole.Button);
        await Expect(sort).ToHaveCountAsync(1);
        await Expect(sort).ToHaveAccessibleNameAsync(new System.Text.RegularExpressions.Regex("Pedido", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        var cells = grid.Locator("tbody tr td:first-child");
        await sort.PressAsync("Enter");
        await Expect(first).ToHaveAttributeAsync("aria-sort", "ascending");
        await Expect(sort).ToBeFocusedAsync();
        Assert.True(await first.EvaluateAsync<bool>("th => parseFloat(getComputedStyle(th).outlineWidth) >= 2"));
        var ascending = await cells.AllTextContentsAsync();
        Assert.Equal(ascending.Order(), ascending);
        await headers.Nth(1).GetByRole(AriaRole.Button).PressAsync("Shift+Enter");
        await Expect(grid.Locator("th[aria-sort]")).ToHaveCountAsync(1);
        await Expect(grid.Locator(".omni-grid-th-sort-idx")).ToHaveCountAsync(2);
        await sort.PressAsync("Space");
        await Expect(first).ToHaveAttributeAsync("aria-sort", "descending");
        var descending = await cells.AllTextContentsAsync();
        Assert.Equal(descending.OrderDescending(), descending);
        Assert.NotEqual(ascending[0], descending[0]);
        await sort.PressAsync("Enter");
        await Expect(grid.Locator("th[aria-sort]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task RowCount_FlatAndHierarchy_IncludesHeaders()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var flat = page.GetByTestId("datagrid-keyboard-navigation").Locator("table").First;
        var tree = page.Locator(".omni-section-demo table[role=treegrid]").First;
        foreach (var grid in new[] { flat, tree })
        {
            await Expect(grid.Locator("tbody tr").First).ToBeVisibleAsync();
            var rows = await grid.EvaluateAsync<int>("table => table.rows.length");
            await Expect(grid).ToHaveAttributeAsync("aria-rowcount", rows.ToString());
        }
    }

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task Resize_NarrowViewport_PreservesColumnsAndContainsScroll(string theme)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, 360);
        await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
        var scroller = page.Locator(".omni-section-demo .omni-grid-scroller:has(.omni-grid-resizer)").First;
        await Expect(scroller).ToBeVisibleAsync();
        Assert.True(await scroller.EvaluateAsync<bool>("""
            el => {
                const headers = [...el.querySelectorAll("thead th.omni-grid-th-sort")];
                return headers.length === 3 && headers.every(h => h.clientWidth >= h.scrollWidth) &&
                    el.scrollWidth > el.clientWidth && document.documentElement.scrollWidth <= innerWidth;
            }
            """));
        var last = scroller.Locator("thead th.omni-grid-th-sort").Last;
        await scroller.EvaluateAsync("""
            host => {
                host.scrollIntoView({ block: 'center' });
                host.scrollLeft = host.scrollWidth;
            }
            """);
        Assert.True(await last.EvaluateAsync<bool>("""
            th => Math.abs(th.getBoundingClientRect().right -
                th.closest('.omni-grid-scroller').getBoundingClientRect().right) <= 1
            """));
        await Expect(last).ToBeInViewportAsync(new() { Ratio = 0.99f });
    }

    [Fact]
    public async Task Resize_BlurDuringDrag_RestoresPreviousColumnWidth()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var grid = page.Locator(".omni-section-demo table:has(.omni-grid-resizer)").First;
        var handle = grid.Locator(".omni-grid-resizer").First;
        var col = grid.Locator("col").First;
        await handle.ScrollIntoViewIfNeededAsync();
        var initial = await col.EvaluateAsync<string>("el => el.style.width");
        var box = (await handle.BoundingBoxAsync())!;
        await page.Mouse.MoveAsync(box.X + 3, box.Y + box.Height / 2);
        await page.Mouse.DownAsync();
        try
        {
            await Expect(page.Locator("body.omni-grid-resizing")).ToHaveCountAsync(1);
            await page.Mouse.MoveAsync(box.X + 53, box.Y + box.Height / 2);
            Assert.NotEqual(initial, await col.EvaluateAsync<string>("el => el.style.width"));
            await page.EvaluateAsync("window.dispatchEvent(new Event('blur'))");
            Assert.Equal(initial, await col.EvaluateAsync<string>("el => el.style.width"));
            await Expect(page.Locator("body.omni-grid-resizing")).ToHaveCountAsync(0);
        }
        finally
        {
            await page.Mouse.UpAsync();
        }
    }

    [Fact]
    public async Task Loading_AllDensities_KeepsNumericAlignmentAndRestoresData()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var loading = page.GetByText("Carregando (Skeleton)", new() { Exact = true });
        var demo = page.Locator(".omni-section-demo").Filter(new() { Has = loading });
        var grid = demo.Locator(".omni-grid");
        var row = grid.Locator("tbody tr").First;
        await page.EvaluateAsync("async () => { await document.fonts.ready; }");
        foreach (var (density, padding) in new[] { ("compact", "7px"), ("comfortable", "12px"), ("spacious", "16px") })
        {
            await page.EvaluateAsync("d => document.documentElement.dataset.density = d", density);
            var heights = await MeasureRowsAsync(grid, padding);
            await loading.ClickAsync();
            var bar = row.Locator(".omni-grid-cell-numeric .omni-grid-skeleton-bar");
            await Expect(bar).ToBeVisibleAsync();
            await Expect(grid).ToHaveAttributeAsync("aria-busy", "true");
            Assert.True(await bar.EvaluateAsync<bool>("""
                el => {
                    const td = el.parentElement;
                    const gap = td.getBoundingClientRect().right - el.getBoundingClientRect().right;
                    return Math.abs(gap - parseFloat(getComputedStyle(td).paddingRight)) < 1;
                }
                """));
            AssertStableHeights(heights, await MeasureRowsAsync(grid, padding), density, "loading");
            await demo.GetByText("Com dados", new() { Exact = true }).ClickAsync();
            await Expect(grid).ToHaveAttributeAsync("aria-busy", "false");
            await Expect(bar).ToHaveCountAsync(0);
            await Expect(row.Locator(".omni-grid-cell-numeric")).ToContainTextAsync("R$");
            AssertStableHeights(heights, await MeasureRowsAsync(grid, padding), density, "restored");
        }

        // The shared minimum must not clip templates taller than a single line.
        var client = row.Locator("td").Nth(1);
        var initialHeight = (await row.BoundingBoxAsync())!.Height;
        await client.EvaluateAsync("cell => cell.append(document.createElement('br'), 'Second line')");
        Assert.True((await row.BoundingBoxAsync())!.Height > initialHeight);
    }

    private static async Task<double[]> MeasureRowsAsync(ILocator grid, string padding)
    {
        var body = grid.Locator("tbody");
        await Expect(body.Locator("td").First).ToHaveCSSAsync("padding-top", padding);
        await Expect(body.Locator("tr")).ToHaveCountAsync(6);
        return await body.EvaluateAsync<double[]>("""
            body => [body, ...body.rows].map(element => element.getBoundingClientRect().height)
            """);
    }

    private static void AssertStableHeights(double[] expected, double[] actual, string density, string phase)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            var target = i == 0 ? "tbody" : $"row {i}";
            Assert.True(Math.Abs(expected[i] - actual[i]) <= 0.5,
                $"{density} / {phase} / {target}: {expected[i]}px -> {actual[i]}px");
        }
    }

    private async Task<IPage> OpenAsync(IBrowserContext context, int width = 1280)
    {
        var page = await BrowserFixture.NewPageAsync(context);
        await page.SetViewportSizeAsync(width, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.Locator(".omni-grid[aria-busy=true]")).ToHaveCountAsync(0);
        return page;
    }
}
