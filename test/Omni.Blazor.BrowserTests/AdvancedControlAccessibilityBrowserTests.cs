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

    [Fact]
    public async Task TreeGrid_Keyboard_MovesFocusAcrossVisibleRowsAndBackToParent()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var rows = page.Locator("table[role=treegrid]").First.Locator("tbody tr[aria-level]");
        var root = rows.First;
        await BrowserFixture.PositionControlAsync(root);
        await root.FocusAsync();
        if (await root.GetAttributeAsync("aria-expanded") == "false") await root.PressAsync("ArrowRight");
        await Expect(root).ToHaveAttributeAsync("aria-expanded", "true");
        await root.PressAsync("ArrowRight");
        await Expect(rows.Nth(1)).ToBeFocusedAsync();
        await rows.Nth(1).PressAsync("ArrowLeft");
        if (await rows.Nth(1).GetAttributeAsync("aria-expanded") == "false" &&
            await rows.Nth(1).EvaluateAsync<bool>("r => document.activeElement === r"))
            await rows.Nth(1).PressAsync("ArrowLeft");
        await Expect(root).ToBeFocusedAsync();
        await root.PressAsync("End");
        await Expect(rows.Last).ToBeFocusedAsync();
        await rows.Last.PressAsync("Home");
        await Expect(root).ToBeFocusedAsync();
        await root.PressAsync("Tab");
        await Expect(root).Not.ToBeFocusedAsync();
    }

    [Theory]
    [InlineData("datagrid", "[data-testid=grid-forecast]", "th .omni-popover-trigger button")]
    [InlineData("tree-grid", ".omni-tree-grid", ".omni-tree-grid-toggle")]
    [InlineData("pivot", ".omni-pivot-config", "summary")]
    [InlineData("spreadsheet", ".omni-spreadsheet", ".sheet-bar button")]
    public async Task GridTools_TouchViewport_ContainsScrollingAndAcceptsTap(string route, string selector, string action)
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 360, height: 800);
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.Locator(".omni-split[data-mobile]").First).ToBeAttachedAsync();
        var root = page.Locator(selector).First;
        var target = root.Locator(action).First;
        await BrowserFixture.PositionControlAsync(target);
        Assert.True(await root.EvaluateAsync<bool>("e => e.clientWidth >= 260 && e.scrollWidth <= e.clientWidth + 1"));
        Assert.True(await target.EvaluateAsync<bool>("e => e.offsetHeight >= 36 && e.offsetWidth >= 36"));
        string? previous = await target.GetAttributeAsync("aria-expanded");
        if (route == "spreadsheet") await root.GetByLabel("Fórmula").FillAsync("=1+2");
        await target.TapAsync();
        if (route == "spreadsheet")
        {
            await Expect(root.Locator("output")).ToHaveTextAsync("#REF!");
            var quantity = root.Locator("td[data-range-row='1'][data-range-column='2']");
            await quantity.TapAsync();
            await Expect(root.GetByLabel("Fórmula")).ToHaveValueAsync("12");
            await root.GetByLabel("Fórmula").FillAsync("=1+2");
            await target.TapAsync();
            await Expect(quantity).ToHaveTextAsync("3");
            await Expect(root.Locator("output")).ToHaveTextAsync("3");
        }
        else if (route == "pivot") await Expect(root).ToHaveAttributeAsync("open", "");
        else await Expect(target).Not.ToHaveAttributeAsync("aria-expanded", previous!);
    }

    [Fact]
    public async Task TreeGrid_VirtualWindow_NavigatesAcrossBoundariesAndRestoresSelection()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("virtual-tree");
        var rows = grid.Locator("tr[aria-rowindex]");
        await Expect(grid.GetByRole(AriaRole.Treegrid)).ToHaveAttributeAsync("aria-rowcount", "5001");
        await Expect(rows).ToHaveCountAsync(12);
        await BrowserFixture.PositionControlAsync(rows.First);
        await rows.First.PressAsync("End");
        var last = grid.Locator("tr[aria-rowindex='5001']");
        await Expect(last).ToBeFocusedAsync();
        await last.PressAsync("Enter");
        await Expect(last).ToHaveAttributeAsync("aria-selected", "true");
        await last.PressAsync("ArrowLeft");
        var parent = grid.Locator("tr[aria-rowindex='4992']");
        await Expect(parent).ToBeFocusedAsync();
        await parent.PressAsync("Home");
        await Expect(grid.Locator("tr[aria-rowindex='2']")).ToBeFocusedAsync();
        await grid.Locator(".omni-tree-grid-scroller").EvaluateAsync("el => el.scrollTop = el.scrollHeight");
        await Expect(last).ToHaveAttributeAsync("aria-selected", "true");
        Assert.InRange(await rows.CountAsync(), 8, 16);
        var search = page.GetByLabel("Buscar por código");
        await search.FillAsync("5009");
        await search.PressAsync("Tab");
        await Expect(rows).ToHaveCountAsync(2);
        await Expect(rows.First).ToContainTextAsync("5000");
        await Expect(rows.Last).ToContainTextAsync("5009");
    }

    [Fact]
    public async Task WaitForNavigationFocusAsync_PausedAnimationFrames_ObservesHeadingFocus()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("data:text/html,<h1 tabindex='-1'>Title</h1>");
        await page.EvaluateAsync("""
            () => {
                window.requestAnimationFrame = () => 0;
                setTimeout(() => document.querySelector('h1').focus(), 150);
            }
            """);
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        Assert.True(await page.EvaluateAsync<bool>("document.activeElement.tagName === 'H1'"));
    }

    [Fact]
    public async Task TreeGrid_TeamEditor_CancelsValidatesAndMovesWithStableKeys()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("tree-teams");
        var rows = grid.Locator("tbody tr");
        var editor = grid.GetByLabel("Nome da equipe");
        await Expect(rows).ToHaveCountAsync(4);
        await BrowserFixture.PositionControlAsync(rows.First);
        await rows.First.PressAsync("Space");
        await Expect(grid.Locator("tr[aria-selected=true]")).ToHaveCountAsync(2);
        await rows.Nth(1).Locator(".tree-edit").PressAsync("Enter");
        await editor.FillAsync("Temporário");
        await grid.Locator(".tree-cancel").PressAsync("Enter");
        await Expect(rows.Nth(1)).ToContainTextAsync("Aplicações");
        await rows.Nth(1).Locator(".tree-edit").PressAsync("Enter");
        await editor.FillAsync("");
        await grid.Locator(".tree-save").PressAsync("Enter");
        await Expect(grid.GetByRole(AriaRole.Alert)).ToContainTextAsync("Informe o nome");
        await editor.FillAsync("Infraestrutura");
        await grid.Locator(".tree-save").PressAsync("Enter");
        await Expect(rows.Nth(1)).ToContainTextAsync("Infraestrutura");
        await rows.Nth(1).GetByRole(AriaRole.Button, new() { Name = "Transferir", Exact = true }).PressAsync("Enter");
        await Expect(rows.Nth(1)).ToContainTextAsync("Operações");
        await rows.First.GetByRole(AriaRole.Button, new() { Name = "Adicionar equipe", Exact = true }).PressAsync("Enter");
        await Expect(rows).ToHaveCountAsync(5);
        await rows.Nth(1).GetByRole(AriaRole.Button, new() { Name = "Remover", Exact = true }).PressAsync("Enter");
        await Expect(rows).ToHaveCountAsync(4);
    }

    [Fact]
    public async Task TreeGrid_ColumnPreferences_RestoresOrderWidthAndPinnedHeader()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("tree-teams");
        await grid.Locator("summary").PressAsync("Enter");
        await grid.Locator(".tree-down").First.PressAsync("Enter");
        await Expect(grid.Locator("th").First).ToHaveTextAsync("Ações");
        await grid.Locator(".tree-widen").First.PressAsync("Enter");
        await grid.Locator(".tree-freeze").First.PressAsync("Enter");
        await page.WaitForFunctionAsync("""
            () => JSON.parse(localStorage.getItem("omni.tree.showcase-teams"))?.frozenColumns === 1
            """);
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(grid.Locator("th[data-pinned]")).ToHaveTextAsync("Ações");
        await Expect(grid.Locator("col").First).ToHaveAttributeAsync("style",
            new System.Text.RegularExpressions.Regex("304px"));
        await Expect(grid.Locator("td[data-pinned]").First).ToHaveCSSAsync("position", "sticky");
    }

    [Fact]
    public async Task TreeGrid_PointerGestures_ResizeReorderAndMoveWithCancellation()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true);
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("tree-teams");
        var rows = grid.Locator("tbody tr");
        var header = grid.Locator("th").First;
        var grip = header.Locator("[data-tree-drag=width]");
        await BrowserFixture.PositionControlAsync(grip);
        await rows.Nth(1).GetByRole(AriaRole.Checkbox).TapAsync();
        await Expect(rows.First.GetByRole(AriaRole.Checkbox)).ToHaveAttributeAsync("aria-checked", "true");
        await BrowserFixture.PositionControlAsync(grip);
        var box = (await grip.BoundingBoxAsync())!;
        var width = (await header.BoundingBoxAsync())!.Width;
        float x = box.X + box.Width / 2;
        float y = box.Y + box.Height / 2;
        await page.Mouse.MoveAsync(x, y);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(x + 40, y);
        await page.Keyboard.PressAsync("Escape");
        await page.Mouse.UpAsync();
        await Expect(grid.Locator("[data-dragging]")).ToHaveCountAsync(0);
        await Expect(grid.Locator("col").First).ToHaveAttributeAsync("style", "width:320px");

        if (context.Browser?.BrowserType.Name == "chromium")
        {
            var session = await context.NewCDPSessionAsync(page);
            try
            {
                foreach (var type in new[] { "touchStart", "touchMove", "touchEnd" })
                {
                    await session.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
                    {
                        ["type"] = type,
                        ["touchPoints"] = type == "touchEnd" ? Array.Empty<object>() :
                            new object[] { new { x = type == "touchStart" ? x : x + 40, y } }
                    });
                }
            }
            finally { await session.DetachAsync(); }
        }
        else
        {
            await page.Mouse.MoveAsync(x, y);
            await page.Mouse.DownAsync();
            await page.Mouse.MoveAsync(x + 40, y);
            await page.Mouse.UpAsync();
        }
        await Expect(grid.Locator("col").First).ToHaveAttributeAsync("style", $"width:{Math.Round(width + 40)}px");
        await header.Locator("[data-tree-drag=order]").DragToAsync(grid.Locator("th").Last);
        await Expect(header).ToHaveTextAsync("Ações");
        await rows.Nth(1).Locator("[data-tree-drag=parent]").DragToAsync(rows.Nth(2).Locator("td").Last);
        await Expect(rows.Nth(1)).ToContainTextAsync("Operações");
        await Expect(rows.Nth(2)).ToContainTextAsync("Aplicações");
        await Expect(grid.Locator("[data-tree-target]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task TreeGrid_Analysis_FiltersGroupsAndRestoresSortOrder()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("tree-hours");
        var rows = grid.Locator("tbody tr");
        await Expect(grid.Locator(".tree-total")).ToContainTextAsync("24 h");
        await grid.Locator(".tree-analysis summary").PressAsync("Enter");
        var fields = grid.Locator(".tree-analysis .tree-column-tools");
        await fields.Nth(1).Locator(".tree-group").ClickAsync();
        await Expect(grid.Locator(".tree-group-label").Nth(1)).ToContainTextAsync("Design (2)");
        await fields.Nth(1).Locator(".tree-group").ClickAsync();
        await fields.Last.Locator(".tree-sort").ClickAsync();
        await Expect(rows.Nth(1)).ToContainTextAsync("Revisão");
        await fields.Nth(1).GetByRole(AriaRole.Textbox).Last.FillAsync("Design");
        await fields.Nth(1).Locator(".tree-filter").ClickAsync();
        await Expect(rows).ToHaveCountAsync(3);
        await Expect(grid.Locator(".tree-total")).ToContainTextAsync("12 h");
        await fields.Nth(1).Locator(".tree-clear").ClickAsync();
        await Expect(rows).ToHaveCountAsync(4);
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(rows.Nth(1)).ToContainTextAsync("Revisão");
    }

    [Fact]
    public async Task TreeGrid_Batch_UpdatesSummaryAndSupportsUndoRedoAndCommit()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("tree-hours");
        var row = grid.Locator("tbody tr").Nth(1);
        var total = grid.Locator(".tree-total");
        await row.Locator(".tree-edit").PressAsync("Enter");
        var input = row.Locator("td").Last.Locator("input").First;
        await input.FillAsync("10");
        await input.PressAsync("Tab");
        await grid.Locator(".tree-save").PressAsync("Enter");
        await Expect(total).ToContainTextAsync("26");
        await grid.Locator(".tree-undo").PressAsync("Enter");
        await Expect(total).ToContainTextAsync("24");
        await grid.Locator(".tree-redo").PressAsync("Enter");
        await Expect(total).ToContainTextAsync("26");
        await grid.Locator(".tree-commit").PressAsync("Enter");
        await Expect(grid.Locator(".tree-commit")).ToHaveCountAsync(0);
        await Expect(total).ToContainTextAsync("26");
        await Expect(grid.Locator(".tree-subtotal")).ToContainTextAsync("26");
    }

    [Fact]
    public async Task TreeGrid_NamedViews_RestoresNestedGroupsAndDeletesWithoutSavingRows()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("tree-hours");
        await grid.Locator(".tree-analysis summary").PressAsync("Enter");
        var fields = grid.Locator(".tree-analysis .tree-column-tools");
        await fields.Nth(1).Locator(".tree-group").ClickAsync();
        await fields.Last.Locator(".tree-group").ClickAsync();
        var labels = grid.Locator(".tree-group-label");
        await Expect(labels).ToHaveCountAsync(7);
        await labels.Filter(new() { HasText = "Design (2)" }).PressAsync("Enter");
        await Expect(grid.Locator("tbody tr")).ToHaveCountAsync(2);
        await grid.Locator(".tree-expand-group").PressAsync("Enter");
        await Expect(grid.Locator("tbody tr")).ToHaveCountAsync(4);
        await grid.Locator(".tree-views summary").PressAsync("Enter");
        await grid.Locator(".tree-views input").FillAsync("Plano");
        await grid.Locator(".tree-views input").PressAsync("Tab");
        await grid.Locator(".tree-view-save").ClickAsync();
        await Expect(grid.Locator(".tree-view-apply")).ToHaveCountAsync(1);
        await page.ReloadAsync();
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await grid.Locator(".tree-views summary").PressAsync("Enter");
        await grid.Locator(".tree-view-apply").ClickAsync();
        await Expect(labels).ToHaveCountAsync(7);
        await grid.Locator(".tree-view-delete").ClickAsync();
        await Expect(grid.Locator(".tree-view-apply")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task TreeGrid_NumberFilterAndBudget_UsesTypedCriterionAndRejectsOvercommit()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("tree-hours");
        await grid.Locator(".tree-analysis summary").PressAsync("Enter");
        var hours = grid.Locator(".tree-analysis .tree-column-tools").Last;
        var number = hours.Locator("input").Last;
        await number.FillAsync("8");
        await number.PressAsync("Tab");
        await hours.Locator(".tree-filter").ClickAsync();
        await Expect(grid.Locator("tbody tr")).ToHaveCountAsync(2);
        await hours.Locator(".tree-clear").ClickAsync();
        await Expect(grid.Locator("tbody tr")).ToHaveCountAsync(4);
        var row = grid.Locator("tbody tr").Nth(1);
        await row.Locator(".tree-edit").PressAsync("Enter");
        var input = row.Locator("td").Last.Locator("input").First;
        await input.FillAsync("30");
        await input.PressAsync("Tab");
        await grid.Locator(".tree-save").PressAsync("Enter");
        await grid.Locator(".tree-commit").PressAsync("Enter");
        await Expect(grid.GetByRole(AriaRole.Alert)).ToContainTextAsync("40 horas");
        await grid.Locator(".tree-discard").PressAsync("Enter");
        await Expect(grid.Locator(".tree-total")).ToContainTextAsync("24 h");
    }

    [Fact]
    public async Task TreeGrid_ColumnPicker_FitsHidesRestoresAndPinsByKeyboard()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("tree-hours");
        await grid.Locator(".tree-settings").First.Locator("summary").PressAsync("Enter");
        await grid.Locator(".tree-fit").First.ClickAsync();
        await Expect(grid.Locator(".tree-column-tools output").First).Not.ToHaveTextAsync("200 px");
        await grid.Locator(".tree-hide").Last.ClickAsync();
        await Expect(grid.Locator("th")).ToHaveCountAsync(2);
        await grid.Locator(".tree-show").ClickAsync();
        await Expect(grid.Locator("th")).ToHaveCountAsync(3);
        await grid.Locator("th").First.PressAsync("Shift+F10");
        await grid.Locator(".tree-context button").First.PressAsync("Enter");
        await Expect(grid.Locator("th").First).ToHaveAttributeAsync("data-pinned", "true");
    }

    [Fact]
    public async Task TreeGrid_QueryProvider_SearchRetainsAncestorsAndPaginatesSiblings()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/tree-grid");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("tree-query");
        await grid.Locator(".omni-tree-grid-toggle").First.ClickAsync();
        await grid.Locator(".omni-tree-more").First.ClickAsync();
        await Expect(grid.Locator("tbody")).ToContainTextAsync("Operações");
        await grid.Locator("input").FillAsync("Plataforma");
        await grid.Locator("input").PressAsync("Tab");
        // The root was expanded before filtering. Wait for its matching child to reload.
        await Expect(grid.Locator(".omni-tree-grid-row")).ToHaveCountAsync(2);
        await Expect(grid.Locator(".omni-tree-grid-toggle").First).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(grid.Locator("tbody")).ToContainTextAsync("Engenharia");
        await Expect(grid.Locator(".omni-tree-more")).ToHaveCountAsync(0);
        await grid.Locator(".omni-tree-grid-toggle").Nth(1).ClickAsync();
        await Expect(grid.Locator("tbody")).ToContainTextAsync("Plataforma");
        await Expect(grid.Locator("tbody")).Not.ToContainTextAsync("Operações");
    }
}
