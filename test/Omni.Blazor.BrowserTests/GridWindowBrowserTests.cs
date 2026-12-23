using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class GridWindowBrowserTests(BrowserFixture fixture, ITestOutputHelper output)
{
    [Theory]
    [InlineData(100, 1366, false)]
    [InlineData(500, 768, true)]
    [InlineData(500, 320, false)]
    public async Task Scroll_MixedWidths_PreservesDraftUntilCancelOrSave(int columns, int width, bool rtl)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, 850);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var sample = page.Locator("[data-testid=grid-forecast]");
        var host = sample.Locator(".omni-grid-scroller");
        if (columns == 500)
            await sample.Locator("input[type=checkbox]").First.EvaluateAsync("e => e.click()");
        await page.WaitForFunctionAsync("""
            n => {
                const host = document.querySelector('[data-testid=grid-forecast] .omni-grid-scroller');
                return host?.style.getPropertyValue('--omni-grid-head-size') && host.scrollWidth > n * 80;
            }
            """, columns);
        if (rtl) await host.EvaluateAsync("e => { e.dir = 'rtl'; e.style.zoom = 1.25; }");
        var row = host.Locator("tbody tr").First;
        var actions = row.Locator(".omni-grid-edit-actions button");
        var editor = row.Locator("input").First;
        await actions.First.EvaluateAsync("e => e.click()");
        await editor.FillAsync("Alterado");
        await editor.BlurAsync();
        for (var cycle = 0; cycle < (rtl ? 5 : 1); cycle++)
        {
            await ScrollToEdgeAsync(host, columns, true);
            Assert.InRange(await row.Locator("td[aria-colindex]").CountAsync(), 2, 34);
            await Expect(editor).ToHaveValueAsync("Alterado");
            await ScrollToEdgeAsync(host, 1, false);
            await Expect(editor).ToHaveValueAsync("Alterado");
        }
        await actions.Nth(1).EvaluateAsync("e => e.click()");
        await Expect(row).ToContainTextAsync("Café");
        await actions.First.EvaluateAsync("e => e.click()");
        await editor.FillAsync("Salvo");
        await editor.BlurAsync();
        await actions.First.EvaluateAsync("e => e.click()");
        await Expect(row).ToContainTextAsync("Salvo");
        var number = host.Locator(".omni-grid-filter-row input").First;
        await number.FillAsync("1");
        await number.BlurAsync();
        await Expect(host.Locator("tbody tr")).ToHaveCountAsync(1);
        await Expect(row).ToContainTextAsync("Salvo");
    }

    [Theory]
    [InlineData("datagrid", "[data-testid=stock-plan]")]
    [InlineData("spreadsheet", ".omni-spreadsheet")]
    public async Task Scroll_BothAxes_PreservesHeaderReferencesAndRowPositions(string route, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var host = page.Locator(selector).Locator(".omni-grid-scroller");
        // Initial markup can precede the viewport observer and the virtual row spacers.
        await host.EvaluateAsync("e => e.scrollIntoView({ block: 'center', behavior: 'instant' })");
        await page.WaitForFunctionAsync("""
            selector => {
                const host = document.querySelector(selector + ' .omni-grid-scroller');
                return host && host.style.getPropertyValue('--omni-grid-head-size') &&
                    host.scrollWidth - host.clientWidth >= 5200 &&
                    host.scrollHeight - host.clientHeight >= 2600;
            }
            """, selector, new() { Timeout = 5000 });
        await Expect(host.Locator("td[aria-colindex='2']").First).ToBeAttachedAsync();
        foreach (var offset in new[] { 0, 5200, 0 })
        {
            await host.EvaluateAsync("(e, x) => e.scrollTo({ left: x, top: x / 2, behavior: 'instant' })", offset);
            await Expect(host.Locator(offset == 0 ? "td[aria-colindex='2']" : "td[aria-colindex='51']").First)
                .ToBeAttachedAsync();
            var firstRow = await host.Locator("thead tr").CountAsync() + 1;
            await Expect(host.Locator($"tbody tr[aria-rowindex='{firstRow}']")).ToHaveCountAsync(offset == 0 ? 1 : 0);
            Assert.True(await host.EvaluateAsync<bool>("""
                host => {
                    const table = host.querySelector("table");
                    const count = Number(table.getAttribute("aria-rowcount"));
                    const cells = [...table.querySelectorAll("tbody td[aria-colindex]")];
                    return cells.length > 0 && cells.every(cell => {
                        const header = document.getElementById(cell.headers);
                        const row = Number(cell.parentElement.getAttribute("aria-rowindex"));
                        return header?.closest("table") === table && header.scope === "col" &&
                            header.getAttribute("aria-colindex") === cell.getAttribute("aria-colindex") &&
                            row > 1 && row <= count;
                    });
                }
                """));
        }
    }

    [Fact]
    public async Task Scroll_GroupedColumns_KeepsBandAlignedAndAboveLeafHeaders()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var host = page.GetByTestId("stock-plan").Locator(".omni-grid-scroller");
        await host.ScrollIntoViewIfNeededAsync();
        var band = host.Locator("thead tr.omni-grid-group-head");
        await Expect(band).ToHaveCSSAsync("display", "table-row");
        foreach (var offset in new[] { 0, 5200, 0 })
        {
            await host.EvaluateAsync("(el, x) => el.scrollTo(x, x / 2)", offset);
            var column = offset == 0 ? 2 : 51;
            await Expect(host.Locator($"td[aria-colindex='{column}']").First).ToBeAttachedAsync();
            await Expect(band).ToBeInViewportAsync();
            Assert.True(await band.EvaluateAsync<bool>("""
                row => {
                    const groups = [...row.querySelectorAll('th[scope=colgroup]:not([aria-hidden])')];
                    const leaf = row.nextElementSibling;
                    return groups.length > 0 && groups.every(group => group.scrollWidth <= group.clientWidth + 1)
                        && row.getBoundingClientRect().bottom <= leaf.getBoundingClientRect().top + 1;
                }
                """));
        }
    }

    [Fact]
    public async Task Scroll_CombinedVirtualization_PreservesPinnedAndLogicalColumns()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var plan = page.GetByTestId("stock-plan");
        var host = plan.Locator(".omni-grid-scroller");
        await host.ScrollIntoViewIfNeededAsync();
        await Expect(host.Locator("th[aria-colindex='2']")).ToBeVisibleAsync();
        await host.EvaluateAsync("e => e.scrollLeft = 5200");
        await Expect(host.Locator("th[aria-colindex='51']")).ToBeAttachedAsync();
        await Expect(host.Locator("th[aria-colindex='2']")).ToHaveCountAsync(0);
        foreach (int index in new[] { 1, 100 })
            await Expect(host.Locator($"th[aria-colindex='{index}']")).ToBeInViewportAsync();
        await plan.GetByLabel("Virtualizar colunas").UncheckAsync();
        await Expect(host.Locator("th[aria-colindex]")).ToHaveCountAsync(100);
        await plan.GetByLabel("Virtualizar colunas").CheckAsync();
        await Expect(host.Locator("th[aria-colindex='2']")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Clipboard_SelectionAndPaste_ValidatesBeforeApplyingAndRecalculates()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var plan = page.GetByTestId("stock-plan");
        var host = plan.Locator(".omni-grid-scroller");
        await host.ScrollIntoViewIfNeededAsync();
        var first = host.Locator("td[data-range-row='0'][data-range-column='1']");
        await first.ClickAsync();
        await Expect(first).ToHaveAttributeAsync("aria-selected", "true");
        var next = host.Locator("td[data-range-row='0'][data-range-column='2']");
        await first.HoverAsync();
        await page.Mouse.DownAsync();
        await next.HoverAsync();
        await page.Mouse.UpAsync();
        await Expect(next).ToHaveAttributeAsync("aria-selected", "true");
        await host.PressAsync("ArrowLeft");
        await Expect(next).ToHaveAttributeAsync("aria-selected", "false");
        await host.PressAsync("Shift+ArrowRight");
        await Expect(host.Locator("td[aria-selected=true]")).ToHaveCountAsync(2);
        var formula = plan.GetByTestId("stock-formula");
        await Expect(formula).ToContainTextAsync("= 3");
        Assert.Equal("1\t2", await ClipboardAsync(host, null));
        await ClipboardAsync(host, "42\tx");
        await Expect(plan.Locator("output")).ToContainTextAsync("inteir");
        await Expect(first).ToHaveTextAsync("1");
        await ClipboardAsync(host, "42\t43");
        await Expect(formula).ToContainTextAsync("= 85");
        Assert.Equal("42\t43", await ClipboardAsync(host, null));
        await plan.GetByText("Desfazer").ClickAsync();
        await Expect(first).ToHaveTextAsync("1");
        await plan.GetByText("Refazer").ClickAsync();
        await Expect(first).ToHaveTextAsync("42");
        await plan.GetByRole(AriaRole.Combobox, new() { Name = "Fórmula da seleção", Exact = true }).ChooseAsync("Máximo");
        await Expect(formula).ToContainTextAsync("= 43");
        await plan.GetByLabel("Lojas sem estoque").CheckAsync();
        await Expect(plan.GetByText("Pares produto/loja zerados")).ToBeVisibleAsync();
        await host.PressAsync("Escape");
        await Expect(host.Locator("td[aria-selected=true]")).ToHaveCountAsync(0);
        var file = await page.RunAndWaitForDownloadAsync(() => plan.GetByText("Exportar para OmniReport").ClickAsync());
        Assert.Equal("omni-estoque.tsv", file.SuggestedFilename);
        var lines = await File.ReadAllLinesAsync((await file.PathAsync())!, TestContext.Current.CancellationToken);
        Assert.Equal(121, lines.Length);
        Assert.Equal("Produto\tTotal", lines[0]);
        Assert.Equal($"Produto 001\t{Enumerable.Range(1, 98).Sum(n => n % 50) + 82}", lines[1]);
    }

    [Fact]
    public async Task Edit_F2AndEnter_StagesBeforeCommit()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var plan = page.GetByTestId("stock-plan");
        await plan.GetByLabel("Edição em lote").CheckAsync();
        var cell = plan.Locator("td[data-range-row='0'][data-range-column='1']");
        await cell.ClickAsync();
        await Expect(cell).ToHaveAttributeAsync("aria-selected", "true");
        await plan.Locator(".omni-grid-scroller").PressAsync("F2");
        var input = cell.Locator("input");
        await input.FillAsync("bad");
        await input.PressAsync("Enter");
        await Expect(input).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(input).ToHaveValueAsync("bad");
        await Expect(input).ToBeFocusedAsync();
        await input.FillAsync("123");
        await input.PressAsync("Enter");
        await Expect(cell).ToHaveAttributeAsync("data-draft", "true");
        var host = plan.Locator(".omni-grid-scroller");
        await host.PressAsync("Control+z");
        await Expect(plan.Locator("td[data-draft]")).ToHaveCountAsync(0);
        await host.PressAsync("Control+Shift+z");
        await Expect(cell).ToHaveAttributeAsync("data-draft", "true");
        await plan.GetByText("Confirmar lote").ClickAsync();
        await Expect(plan.Locator("td[data-draft]")).ToHaveCountAsync(0);
        await Expect(cell).ToHaveTextAsync("123");
    }

    private static Task<string> ClipboardAsync(ILocator host, string? content) =>
        host.EvaluateAsync<string>("""
            (host, text) => {
                // Firefox gives the event its own store even when passed a DataTransfer.
                const event = new ClipboardEvent(text === null ? 'copy' : 'paste',
                    { clipboardData: new DataTransfer(), bubbles: true, cancelable: true });
                if (text !== null) event.clipboardData.setData('text/plain', text);
                host.dispatchEvent(event);
                return event.clipboardData.getData('text/plain');
            }
            """, content);

    private async Task ScrollToEdgeAsync(ILocator host, int column, bool end)
    {
        // Observe the actual DOM commit before scrolling, independently of Playwright polling.
        var elapsed = await host.EvaluateAsync<double>("""
            (host, [column, end]) => new Promise((resolve, reject) => {
                const start = performance.now();
                const selector = 'th[aria-colindex="' + column + '"]';
                const stop = () => { observer.disconnect(); clearTimeout(timeout); };
                const check = () => {
                    if (!host.querySelector(selector)) return;
                    stop();
                    resolve(performance.now() - start);
                };
                const observer = new MutationObserver(check);
                observer.observe(host, { childList: true, subtree: true, attributes: true, attributeFilter: ['aria-colindex'] });
                const timeout = setTimeout(() => {
                    stop();
                    reject(new Error(JSON.stringify({ left: host.scrollLeft, width: host.clientWidth,
                        total: host.scrollWidth, headers: [...host.querySelectorAll('th[aria-colindex]')].map(e => e.ariaColIndex) })));
                }, 5000);
                host.scrollLeft = end ? (host.dir === 'rtl' ? -1 : 1) * host.scrollWidth : 0;
                check();
            })
            """, new object[] { column, end });
        output.WriteLine($"column={column} elapsedMs={elapsed:F1}");
        Assert.InRange(elapsed, 0, 5000);
    }

    [Fact]
    public async Task Edit_TabAndEnter_MoveSelectionAndKeepFocus()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var plan = page.GetByTestId("stock-plan");
        var host = plan.Locator(".omni-grid-scroller");
        await host.Locator("td[data-range-row='0'][data-range-column='1']").ClickAsync();
        await host.PressAsync("F2");
        var input = host.Locator(".omni-grid-cell-editor");
        await input.PressAsync("Tab");
        await Expect(host).ToBeFocusedAsync();
        await Expect(host).ToHaveAttributeAsync("data-range-end-column", "2");
        await host.PressAsync("Enter");
        await input.PressAsync("Enter");
        await Expect(host).ToHaveAttributeAsync("data-range-end-row", "1");
        await Expect(host).ToBeFocusedAsync();
        await Expect(plan.Locator(".omni-grid-summary")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task StockFormat_ChangeThresholdAndReset_UpdatesVisibleIndicators()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var plan = page.GetByTestId("stock-plan");
        await plan.Locator("details summary").First.ClickAsync();
        var input = plan.Locator("details input:not([type=hidden])").First;
        await input.FillAsync("100");
        await input.PressAsync("Tab");
        var cell = plan.Locator("td[data-range-row='0'][data-range-column='1']");
        await Expect(cell).ToContainTextAsync("Baixo");
        await plan.GetByRole(AriaRole.Button, new() { Name = "Restaurar formatação" }).ClickAsync();
        await Expect(cell).Not.ToContainTextAsync("Baixo");
    }

    [Fact]
    public async Task GridAppearance_ThemesAndDensities_KeepHeadersAndDetailsAccessible()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        foreach (string route in new[] { "datagrid", "pivot" })
        {
            await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
            await BrowserFixture.WaitForNavigationFocusAsync(page);
            var target = route == "datagrid" ? page.GetByTestId("grid-forecast") : page.Locator(".omni-pivot-config").First.Locator("..");
            await target.ScrollIntoViewIfNeededAsync();
            foreach (string theme in new[] { "light", "dark" })
            {
                foreach (string density in new[] { "compact", "comfortable", "spacious" })
                {
                    var result = await target.EvaluateAsync<bool>("""
                        async (root, settings) => {
                            Object.assign(document.documentElement.dataset, settings);
                            await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
                            const button = root.querySelector('th .omni-popover-trigger button, .omni-pivot-detail');
                            if (!button) return false;
                            const bounds = button.getBoundingClientRect();
                            const cell = button.closest('th,td').getBoundingClientRect();
                            return bounds.width > 0 && bounds.height > 0 && bounds.left >= cell.left - 1 &&
                                bounds.right <= cell.right + 1 && bounds.top >= cell.top - 1 && bounds.bottom <= cell.bottom + 1;
                        }
                        """, new { theme, density });
                    Assert.True(result, $"{route} {theme} {density}");
                }
            }
            if (route == "pivot")
            {
                await target.Locator(".omni-pivot-detail").First.ClickAsync();
                await Expect(page.GetByRole(AriaRole.Region, new() { Name = "Registros de origem" }).Locator("tbody tr").First).ToBeVisibleAsync();
            }
        }
    }

    [Fact]
    public async Task ColumnMenu_FitAndReset_RestoresOriginalWidth()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("grid-forecast");
        var menu = grid.Locator("th .omni-popover-trigger button").First;
        await BrowserFixture.PositionControlAsync(menu);
        var column = grid.Locator("col[id]").First;
        var declared = new System.Text.RegularExpressions.Regex(@"width:\s*180px");
        await Expect(column).ToHaveAttributeAsync("style", declared);
        await menu.PressAsync("Enter");
        await grid.GetByRole(AriaRole.Menuitem, new() { Name = "Ajustar largura" }).ClickAsync();
        await Expect(column).Not.ToHaveAttributeAsync("style", declared);
        await menu.PressAsync("Enter");
        await grid.GetByRole(AriaRole.Menuitem, new() { Name = "Restaurar largura" }).ClickAsync();
        await Expect(column).ToHaveAttributeAsync("style", declared);
    }

    [Fact]
    public async Task NavigateToErrorAsync_OffscreenDraft_ReturnsFocusToInvalidQuantity()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datagrid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var plan = page.GetByTestId("stock-plan");
        await plan.GetByLabel("Edição em lote").CheckAsync();
        var host = plan.Locator(".omni-grid-scroller");
        var cell = host.Locator("td[data-range-row='0'][data-range-column='1']");
        await cell.ClickAsync();
        await Expect(cell).ToHaveAttributeAsync("aria-selected", "true");
        await ClipboardAsync(host, "invalid");
        await Expect(cell).ToHaveAttributeAsync("aria-invalid", "true");
        await host.EvaluateAsync("el => el.scrollLeft = el.scrollWidth");
        await Expect(cell).ToHaveCountAsync(0);
        await plan.Locator(".omni-grid-issues button").First.PressAsync("Enter");
        await Expect(cell).ToBeFocusedAsync();
        await Expect(cell).ToHaveAttributeAsync("aria-invalid", "true");
        await plan.GetByText("Cancelar lote").ClickAsync();
        await Expect(plan.Locator(".omni-grid-issues")).ToHaveCountAsync(0);
    }
}
