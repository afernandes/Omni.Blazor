using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class SelectBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Paged_provider_load_more_action_uses_the_shared_select_style()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();

        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await page.GetByTestId("select-interactive").WaitForAsync(
            new() { State = WaitForSelectorState.Attached });
        ILocator sectionTitle = page.Locator(".omni-section-title")
            .Filter(new() { HasTextString = "SELECT — PROVIDER PAGINADO" });
        await sectionTitle.WaitForAsync();

        await page.GetByRole(AriaRole.Combobox, new() { Name = "Categoria remota", Exact = true }).ClickAsync();

        ILocator option = page.Locator("button.omni-select-option").First;
        ILocator loadMore = page.Locator("button.omni-select-load-more");
        await loadMore.WaitForAsync();
        ILocator list = page.GetByRole(AriaRole.Listbox, new() { Name = "Categoria remota", Exact = true });
        await Assertions.Expect(list.GetByRole(AriaRole.Option).First).ToBeVisibleAsync();
        await Assertions.Expect(list.Locator(".omni-select-load-more")).ToHaveCountAsync(0);

        Assert.Equal("none", await loadMore.EvaluateAsync<string>(
            "element => getComputedStyle(element).appearance"));
        Assert.Equal("flex", await loadMore.EvaluateAsync<string>(
            "element => getComputedStyle(element).display"));

        double optionWidth = await option.EvaluateAsync<double>(
            "element => element.getBoundingClientRect().width");
        double actionWidth = await loadMore.EvaluateAsync<double>(
            "element => element.getBoundingClientRect().width");
        double actionHeight = await loadMore.EvaluateAsync<double>(
            "element => element.getBoundingClientRect().height");

        Assert.InRange(Math.Abs(actionWidth - optionWidth), 0, 1);
        Assert.True(actionHeight >= 34, $"Expected a 34px action row, but found {actionHeight}px.");
        Assert.Equal("solid", await loadMore.EvaluateAsync<string>(
            "element => getComputedStyle(element).borderTopStyle"));

        string backgroundBeforeHover = await loadMore.EvaluateAsync<string>(
            "element => getComputedStyle(element).backgroundColor");
        await loadMore.HoverAsync();
        string backgroundAfterHover = await loadMore.EvaluateAsync<string>(
            "element => getComputedStyle(element).backgroundColor");
        Assert.NotEqual(backgroundBeforeHover, backgroundAfterHover);
    }

    [Fact]
    public async Task Open_LargeLocalListSL04_VirtualizesAndRevealsKeyboardTarget()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var trigger = page.GetByRole(AriaRole.Combobox, new() { Name = "Código", Exact = true });
        await trigger.ClickAsync();
        await trigger.FocusAsync();
        var options = page.GetByRole(AriaRole.Listbox, new() { Name = "Código" }).GetByRole(AriaRole.Option);
        await Assertions.Expect(options.First).ToHaveTextAsync("1");
        Assert.InRange(await options.CountAsync(), 1, 50);
        await trigger.PressAsync("End");
        var last = page.GetByRole(AriaRole.Option, new() { Name = "1000", Exact = true });
        await Assertions.Expect(last).ToBeInViewportAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-activedescendant", (await last.GetAttributeAsync("id"))!);
        await trigger.PressAsync("Home");
        await Assertions.Expect(page.GetByRole(AriaRole.Option, new() { Name = "1", Exact = true })).ToBeInViewportAsync();
        await trigger.PressAsync("End");
        await Assertions.Expect(last).ToBeInViewportAsync();
        await trigger.PressAsync("Enter");
        await Assertions.Expect(trigger).ToHaveTextAsync("1000");
        await Assertions.Expect(trigger).Not.ToHaveAttributeAsync("aria-activedescendant", new System.Text.RegularExpressions.Regex(".+"));
    }

    [Fact]
    public async Task Submit_TouchKeyboardAndVirtualListsSL12_ValidatesAndCommitsSelection()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 360, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var terminal = page.GetByTestId("selection-terminal");
        var submit = terminal.GetByRole(AriaRole.Button, new() { Name = "Confirmar seleção" });
        await submit.TapAsync();
        await Assertions.Expect(terminal.GetByText("Escolha um produto.")).ToBeVisibleAsync();
        await Assertions.Expect(terminal.GetByText("Escolha pelo menos um destino.")).ToBeVisibleAsync();

        var input = terminal.Locator("#terminal-product");
        await input.FocusAsync();
        var products = terminal.Locator(".omni-autocomplete-panel [role=option]");
        await Assertions.Expect(products.First).ToHaveTextAsync("0001");
        Assert.InRange(await products.CountAsync(), 1, 38);
        await input.PressAsync("End");
        await Assertions.Expect(terminal.GetByRole(AriaRole.Option, new() { Name = "1000" })).ToBeInViewportAsync();
        await input.PressAsync("Escape");
        await terminal.Locator("[data-vk-text='9']:visible").First.TapAsync();
        await Assertions.Expect(input).ToHaveValueAsync("9");
        await Assertions.Expect(products.First).ToHaveTextAsync("0009");
        await input.PressAsync("Enter");
        await Assertions.Expect(input).ToHaveValueAsync("0009");

        var trigger = terminal.GetByRole(AriaRole.Combobox, new() { Name = "Destinos", Exact = true });
        await trigger.TapAsync();
        var list = terminal.GetByRole(AriaRole.Listbox, new() { Name = "Destinos" });
        await Assertions.Expect(list).ToHaveAttributeAsync("aria-keyshortcuts", "Control+A Meta+A");
        await list.PressAsync("End");
        var last = list.GetByRole(AriaRole.Option, new() { Name = "1000", Exact = true });
        await Assertions.Expect(last).ToBeInViewportAsync();
        await Assertions.Expect(list).ToHaveAttributeAsync("aria-activedescendant", (await last.GetAttributeAsync("id"))!);
        await list.PressAsync("Enter");
        await Assertions.Expect(last).ToHaveAttributeAsync("aria-selected", "true");
        await list.PressAsync("Escape");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        await submit.TapAsync();
        await Assertions.Expect(terminal.Locator("output")).ToHaveTextAsync("Produto 0009 · Destinos 1000");
        await terminal.Locator(".omni-multiselect-chip-x").TapAsync();
        await Assertions.Expect(terminal.Locator("output")).ToBeEmptyAsync();
        await submit.TapAsync();
        await Assertions.Expect(terminal.GetByText("Escolha pelo menos um destino.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Scroll_RemoteOptionsSL18_AppendsPagesAndPreservesSelection()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("remote-selection");
        var input = demo.Locator(".omni-autocomplete-input");
        await input.ScrollIntoViewIfNeededAsync();
        await input.FocusAsync();
        var panel = demo.Locator(".omni-autocomplete-panel");
        await LoadPagesAsync(panel);
        await input.PressAsync("End");
        await Assertions.Expect(panel.GetByText("Produto 0300")).ToBeInViewportAsync();
        await input.PressAsync("Escape");

        var overflow = demo.Locator(".omni-multiselect-overflow");
        await Assertions.Expect(overflow).ToHaveTextAsync("+1");
        await Assertions.Expect(demo.Locator(".omni-multiselect-chip").First).ToContainTextAsync("Produto 0998");
        await demo.GetByRole(AriaRole.Combobox, new() { Name = "Produtos do pedido", Exact = true }).ClickAsync();
        var list = demo.Locator(".omni-listbox-multi");
        await LoadPagesAsync(list);
        await list.PressAsync("End");
        await Assertions.Expect(list.GetByText("Produto 0300")).ToBeInViewportAsync();
        await list.PressAsync("Enter");
        await Assertions.Expect(overflow).ToHaveTextAsync("+2");
        await Assertions.Expect(demo.Locator("output")).ToContainTextAsync("0300");
        await list.PressAsync("Escape");

        var lookup = page.GetByRole(AriaRole.Combobox, new() { Name = "Cidade de referência", Exact = true });
        await lookup.ClickAsync();
        await page.GetByRole(AriaRole.Group, new() { Name = "Nordeste" }).GetByText("Salvador").ClickAsync();
        await Assertions.Expect(page.GetByText("UF → BA")).ToBeVisibleAsync();

        static async Task LoadPagesAsync(ILocator panel)
        {
            var suggestions = panel.GetByRole(AriaRole.Option);
            await Assertions.Expect(suggestions).ToHaveCountAsync(50);
            for (var previous = 50; previous < 300; previous += 50)
            {
                await panel.EvaluateAsync("el => el.scrollTop = el.scrollHeight");
                var next = previous + 50;
                if (next <= 200)
                    await Assertions.Expect(suggestions).ToHaveCountAsync(next);
                else
                    await Assertions.Expect(suggestions.First).ToHaveAttributeAsync("aria-setsize", next.ToString());
                await Assertions.Expect(panel.GetByText($"Produto {previous:0000}")).ToBeInViewportAsync();
            }
            Assert.InRange(await suggestions.CountAsync(), 1, 38);
        }
    }

    [Fact]
    public async Task End_DistantRemoteRangeSL21_SkipsIntermediatePages()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("range-selection");
        var trigger = demo.GetByRole(AriaRole.Combobox);
        await trigger.ClickAsync();
        var options = demo.GetByRole(AriaRole.Option);
        await Assertions.Expect(options.First).ToHaveAttributeAsync("aria-setsize", "100000");
        await trigger.PressAsync("End");
        var last = demo.GetByRole(AriaRole.Option, new() { Name = "100000", Exact = true });
        await Assertions.Expect(last).ToBeInViewportAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-activedescendant", (await last.GetAttributeAsync("id"))!);
        Assert.InRange(await options.CountAsync(), 1, 38);
        await trigger.PressAsync("Enter");
        var output = demo.Locator("output");
        await Assertions.Expect(output).ToContainTextAsync("Código 100000");
        var rows = int.Parse((await output.GetAttributeAsync("data-rows"))!);
        var offset = int.Parse((await output.GetAttributeAsync("data-offset"))!);
        Assert.InRange(rows, 1, 152);
        Assert.InRange(offset, 99962, 99999);
        Xunit.TestContext.Current.TestOutputHelper!.WriteLine($"SL21 rows={rows} offset={offset}");
    }

    [Fact]
    public async Task Search_TypedChipsSL24_PreservesKeyboardAndAccessibleNames()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("typed-states");
        var trigger = demo.GetByRole(AriaRole.Combobox, new() { Name = "Cidades de destino" });
        await trigger.FocusAsync();
        await trigger.PressAsync("Enter");
        var input = demo.GetByRole(AriaRole.Textbox, new() { Name = "Cidades de destino" });
        await Assertions.Expect(input).ToBeFocusedAsync();
        await input.FillAsync("sao");
        var options = demo.GetByRole(AriaRole.Option);
        await Assertions.Expect(options).ToHaveCountAsync(1);
        await Assertions.Expect(options).ToHaveAccessibleNameAsync("São Paulo");
        await input.FillAsync("rj");
        await Assertions.Expect(options).ToHaveAccessibleNameAsync("Rio de Janeiro");
        await input.PressAsync("ArrowDown");
        var list = demo.GetByRole(AriaRole.Listbox);
        await Assertions.Expect(list).ToBeFocusedAsync();
        await list.PressAsync("Home");
        await list.PressAsync("Enter");
        await Assertions.Expect(demo.Locator("output")).ToContainTextAsync("SP, RJ");
        await list.PressAsync("Escape");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        await demo.GetByRole(AriaRole.Button, new() { Name = "Rio de Janeiro" }).ClickAsync();
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("UFs → SP");
    }

    [Fact]
    public async Task End_SearchableRangesSL25_SelectsAbsoluteRowsAndRestartsSearch()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("code-ranges");
        var input = demo.Locator(".omni-autocomplete-input");
        await input.ScrollIntoViewIfNeededAsync();
        await input.FocusAsync();
        var choices = demo.GetByRole(AriaRole.Option);
        await Assertions.Expect(choices.First).ToHaveAttributeAsync("aria-setsize", "100000");
        await input.PressAsync("End");
        await Assertions.Expect(demo.GetByText("100000", new() { Exact = true })).ToBeInViewportAsync();
        await input.PressAsync("Enter");
        await Assertions.Expect(input).ToHaveValueAsync("100000");
        await demo.Locator(".omni-multiselect-trigger").ClickAsync();
        var list = demo.GetByRole(AriaRole.Listbox);
        await Assertions.Expect(choices.First).ToHaveAttributeAsync("aria-setsize", "100000");
        await list.PressAsync("End");
        var last = list.GetByRole(AriaRole.Option, new() { Name = "100000", Exact = true });
        await Assertions.Expect(last).ToBeInViewportAsync();
        await Assertions.Expect(last).ToHaveAttributeAsync("aria-posinset", "100000");
        await Assertions.Expect(list).ToHaveAttributeAsync("aria-activedescendant", (await last.GetAttributeAsync("id"))!);
        await list.PressAsync("Enter");
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("100000 · 100000");
        await demo.Locator(".omni-multiselect-search input").FillAsync("00000");
        await Assertions.Expect(choices).ToHaveCountAsync(9);
        await list.PressAsync("Home");
        await list.PressAsync("Enter");
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("100000 · 100000, 000001");
    }

    [Fact]
    public async Task Search_CityGridSL27_SelectsBySecondaryColumn()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("city-grid");
        await demo.GetByRole(AriaRole.Combobox, new() { Name = "Cidade de entrega" }).ClickAsync();
        var panel = page.Locator(".omni-entity-picker-panel");
        await panel.Locator("input.omni-input").First.FillAsync("rj");
        await Assertions.Expect(panel.Locator("tbody tr")).ToHaveCountAsync(1);
        await panel.GetByText("Rio de Janeiro", new() { Exact = true }).ClickAsync();
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("UF escolhida RJ");
    }

    [Fact]
    public async Task Change_RegionSL26_ResetsDependentKey()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("region-cascade");
        var triggers = demo.Locator(".omni-select-trigger");
        await triggers.First.ClickAsync();
        await demo.GetByRole(AriaRole.Option, new() { Name = "Sul", Exact = true }).ClickAsync();
        await triggers.Last.ClickAsync();
        await demo.GetByRole(AriaRole.Option, new() { Name = "Curitiba" }).ClickAsync();
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Destino PR");
        await demo.Locator(".omni-multiselect-trigger").ClickAsync();
        await demo.GetByRole(AriaRole.Option, new() { Name = "PR Centro" }).ClickAsync();
        await Assertions.Expect(demo.Locator(".omni-multiselect-chip")).ToHaveCountAsync(1);
        await page.Keyboard.PressAsync("Escape");
        await triggers.First.ClickAsync();
        await demo.GetByRole(AriaRole.Option, new() { Name = "Sudeste" }).ClickAsync();
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Destino —");
        await Assertions.Expect(demo.Locator(".omni-multiselect-chip")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Exclude_LastRemoteKeySL28_PreservesScopeBetweenWindows()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("code-ranges");
        await demo.Locator(".omni-multiselect-trigger").ClickAsync();
        await demo.Locator(".omni-multiselect-clear").ClickAsync();
        await Assertions.Expect(demo.Locator("output")).ToContainTextAsync("100000");
        var list = demo.GetByRole(AriaRole.Listbox);
        await list.PressAsync("End");
        var last = list.GetByRole(AriaRole.Option, new() { Name = "100000", Exact = true });
        await Assertions.Expect(last).ToBeInViewportAsync();
        await Assertions.Expect(last).ToHaveAttributeAsync("aria-selected", "true");
        await list.PressAsync("Enter");
        await Assertions.Expect(demo.Locator("output")).ToContainTextAsync("99999");
        await list.PressAsync("Home");
        await Assertions.Expect(list.GetByText("000001")).ToBeInViewportAsync();
        await list.PressAsync("End");
        await Assertions.Expect(last).ToBeInViewportAsync();
        await Assertions.Expect(last).ToHaveAttributeAsync("aria-selected", "false");
        await list.PressAsync("Enter");
        await Assertions.Expect(demo.Locator("output")).ToContainTextAsync("100000");
    }

    [Fact]
    public async Task Check_TreeSL29_UsesKeyboardAndReportsPartialParent()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("location-tree");
        var tree = demo.GetByRole(AriaRole.Tree, new() { Name = "Locais de entrega" });
        var root = tree.GetByRole(AriaRole.Treeitem).First;
        await root.PressAsync("Enter");
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Locais selecionados 3");
        await root.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(tree.GetByRole(AriaRole.Checkbox).First).ToHaveAttributeAsync("aria-checked", "mixed");
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Locais selecionados 1");
    }

    [Fact]
    public async Task Search_LazyCitiesSL34_ExpandsPathAndSelectsLeaf()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("lazy-cities");
        await demo.GetByLabel("Pesquisar cidade").FillAsync("Curit");
        await demo.GetByRole(AriaRole.Button, new() { Name = "Cidades por região" }).ClickAsync();
        var tree = demo.GetByRole(AriaRole.Tree);
        await Assertions.Expect(tree.GetByRole(AriaRole.Treeitem)).ToHaveCountAsync(2);
        await tree.GetByRole(AriaRole.Checkbox, new() { Name = "Curitiba" }).ClickAsync();
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Curitiba");
    }

    [Theory]
    [InlineData(360)]
    [InlineData(1280)]
    public async Task Render_SelectionThemesSL36_PreservesNamesAndVisibleControls(int width)
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: width == 360, width: width, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var cities = page.GetByTestId("lazy-cities");
        var trigger = cities.GetByRole(AriaRole.Button, new() { Name = "Cidades por região" });
        foreach (var theme in new[] { "light", "dark" })
        {
            foreach (var density in new[] { "compact", "comfortable", "spacious" })
            {
                await page.EvaluateAsync("values => Object.assign(document.documentElement.dataset, values)",
                    new { theme, density });
                await Assertions.Expect(trigger).ToBeVisibleAsync();
                Assert.True(await trigger.EvaluateAsync<bool>(
                    "el => el.getBoundingClientRect().right <= innerWidth + 1 && el.getBoundingClientRect().left >= 0"));
            }
        }
        await page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        if (width == 360) await trigger.TapAsync();
        else await trigger.PressAsync("Enter");
        var tree = cities.GetByRole(AriaRole.Tree);
        await Assertions.Expect(tree).ToBeVisibleAsync();
        await tree.Locator(".omni-tree-toggle").First.ClickAsync();
        await Assertions.Expect(tree.GetByRole(AriaRole.Checkbox, new() { Name = "Curitiba" })).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(tree).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(360)]
    [InlineData(1280)]
    public async Task Open_AdaptiveChoicesSL41_KeepsBatchActionsReachable(int width)
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: width == 360, width: width, height: 800);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("choice-tools");
        var trigger = demo.GetByRole(AriaRole.Combobox);
        if (width == 360)
            await trigger.TapAsync();
        else
            await trigger.ClickAsync();

        var panel = demo.GetByRole(AriaRole.Dialog);
        var close = demo.Locator(".omni-choice-header button");
        await Assertions.Expect(panel).ToBeVisibleAsync();
        if (width == 360)
        {
            await Assertions.Expect(close).ToBeVisibleAsync();
            await page.WaitForFunctionAsync("""
                () => {
                    const box = document.querySelector('[data-testid="choice-tools"] [role="dialog"]').getBoundingClientRect();
                    return box.left >= -1 && box.right <= innerWidth + 1 && box.width >= 320 && Math.abs(innerHeight - box.bottom) < 3;
                }
                """);
        }
        else
            await Assertions.Expect(close).ToBeHiddenAsync();

        await demo.Locator("textarea").FillAsync("CAF\nCHA");
        await demo.Locator(".omni-choice-apply").ClickAsync();
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Café, Chá");
        if (width == 360)
            await close.TapAsync();
        else
            await demo.Locator("textarea").PressAsync("Escape");
        await Assertions.Expect(panel).ToBeHiddenAsync();
        await Assertions.Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Search_ChoiceToolsSL42_HighlightsAndCreatesOnlyOnRequest()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("choice-tools");
        await demo.GetByRole(AriaRole.Combobox).ClickAsync();
        var search = demo.Locator(".omni-multiselect-search input");
        await demo.Locator(":popover-open .omni-choice-shortcuts button").ClickAsync();
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Mel");
        await search.FillAsync("cafe");
        await Assertions.Expect(demo.Locator("mark")).ToHaveCountAsync(2);
        await search.FillAsync("Gengibre");
        var create = demo.Locator(".omni-choice-create");
        await Assertions.Expect(create).ToBeVisibleAsync();
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Mel");
        await create.ClickAsync();
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Mel, Gengibre");
    }

    [Fact]
    public async Task Resize_FocusedSheetSL45_PreservesKeyboardPathAndDraft()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 720);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("choice-tools");
        var trigger = demo.GetByRole(AriaRole.Combobox);
        await trigger.FocusAsync();
        await trigger.PressAsync("ArrowDown");
        var search = demo.Locator(".omni-multiselect-search input");
        await Assertions.Expect(search).ToBeFocusedAsync();
        await Assertions.Expect(demo.GetByRole(AriaRole.Dialog)).ToHaveAccessibleNameAsync("Produtos em lote");
        await search.FillAsync("cafe");
        await Assertions.Expect(demo.Locator("mark")).ToHaveCountAsync(2);
        await search.PressAsync("Shift+Tab");
        var close = demo.Locator(".omni-choice-header button");
        await Assertions.Expect(close).ToBeFocusedAsync();
        await page.SetViewportSizeAsync(1024, 720);
        await Assertions.Expect(demo.Locator("[data-sheet-width]")).ToHaveCountAsync(0);
        await Assertions.Expect(close).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(search).ToBeFocusedAsync();
        await Assertions.Expect(close).ToBeHiddenAsync();
        await Assertions.Expect(search).ToHaveValueAsync("cafe");
        await page.SetViewportSizeAsync(360, 640);
        await Assertions.Expect(close).ToBeVisibleAsync();
        await search.PressAsync("Escape");
        await Assertions.Expect(trigger).ToBeFocusedAsync();
        await Assertions.Expect(demo.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("grid")]
    [InlineData("dialog")]
    [InlineData("drawer")]
    public async Task Open_NestedChoicesSL52_ExposesUnclippedOptionsAndKeepsParentOpen(string host)
    {
        await using var context = await fixture.CreateContextAsync(width: 1024, height: 740);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var section = page.GetByTestId("choice-containers");
        var grid = section.GetByTestId("channel-grid");
        if (host != "grid")
        {
            var text = host == "dialog" ? "Abrir janela" : "Abrir painel lateral";
            await section.GetByRole(AriaRole.Button, new() { Name = text }).ClickAsync();
            grid = page.GetByTestId("channel-grid").Last;
            await Assertions.Expect(page.GetByTestId("channel-grid")).ToHaveCountAsync(2);
        }

        var trigger = grid.GetByRole(AriaRole.Combobox, new() { Name = "Canais de venda" });
        await trigger.EvaluateAsync("""
            el => {
                const container = el.closest('[data-testid="channel-grid"]');
                container.style.cssText += ';height:128px;overflow:auto;contain:paint';
                container.scrollTop = 20;
            }
            """);
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.ClickAsync();
        var last = grid.GetByRole(AriaRole.Option, new() { Name = "Quiosque" });
        await Assertions.Expect(last).ToBeVisibleAsync();
        // A clipped option may have a layout box without being reachable by pointer.
        await Assertions.Expect(last).ToBeInViewportAsync();
        await last.ClickAsync();
        await Assertions.Expect(grid.Locator("output")).ToHaveTextAsync("Quiosque");
        await grid.Locator(".omni-multiselect-search input").PressAsync("Escape");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(trigger).ToBeFocusedAsync();
        await Assertions.Expect(grid).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(".omni-select-trigger")]
    [InlineData(".omni-autocomplete-input")]
    public async Task Navigate_RtlChoicesSL53_AlignsActiveOptionAndPreservesForcedColorFocus(string selector)
    {
        await using var context = await fixture.CreateContextAsync(width: 390, height: 660);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByTestId("select-interactive").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.EvaluateAsync("() => document.documentElement.dir = 'rtl'");
        var trigger = page.Locator($".omni-section-demo {selector}").First;
        await trigger.ClickAsync();
        await trigger.PressAsync("ArrowDown");
        var active = page.Locator("[role=option].omni-active:visible").First;
        await Assertions.Expect(active).ToBeVisibleAsync();
        foreach (var theme in new[] { "light", "dark" })
        {
            foreach (var density in new[] { "compact", "comfortable", "spacious" })
            {
                await page.EvaluateAsync("values => Object.assign(document.documentElement.dataset, values)",
                    new { theme, density });
                await Assertions.Expect(active).ToBeInViewportAsync();
                Assert.True(await active.EvaluateAsync<bool>("""
                    e => {
                        const css = getComputedStyle(e);
                        const box = e.getBoundingClientRect();
                        return css.direction === 'rtl' && ['start', 'right'].includes(css.textAlign)
                            && box.left >= -1 && box.right <= innerWidth + 1;
                    }
                    """));
            }
        }
        await page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        if (await page.EvaluateAsync<bool>("() => matchMedia('(forced-colors: active)').matches"))
        {
            await Assertions.Expect(active).ToHaveCSSAsync("outline-style", "solid");
            await Assertions.Expect(active).ToHaveCSSAsync("outline-width", "2px");
        }
        await trigger.PressAsync("Escape");
        await Assertions.Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Open_DelayedFavoritePanelSL55_OnlyExposesPositionedShortcutAndPreservesSearch()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var demo = page.GetByTestId("choice-tools");
        await demo.GetByRole(AriaRole.Combobox).ClickAsync();
        var favorite = demo.Locator(":popover-open .omni-choice-shortcuts button");
        await Assertions.Expect(favorite).ToBeVisibleAsync();
        // Reproduce the markup received before the registration round trip, without relying on network timing.
        var exposed = await favorite.EvaluateAsync<int>("""
            async button => {
                const panel = button.closest('.omni-popover');
                const pending = panel.cloneNode(true);
                pending.removeAttribute('popover');
                pending.removeAttribute('style');
                pending.removeAttribute('data-tvs-pos-init');
                pending.querySelectorAll('[id]').forEach(node => node.removeAttribute('id'));
                pending.removeAttribute('id');
                panel.after(pending);
                try {
                    let frames = 0;
                    for (let i = 0; i < 5; i++) {
                        await new Promise(requestAnimationFrame);
                        const shortcut = pending.querySelector('.omni-choice-shortcuts button');
                        const css = getComputedStyle(shortcut);
                        if (shortcut.getClientRects().length && css.visibility === 'visible' && css.pointerEvents !== 'none')
                            frames++;
                    }
                    return frames;
                } finally { pending.remove(); }
            }
            """);
        await favorite.ClickAsync();
        await demo.Locator(".omni-multiselect-search input").FillAsync("cafe");
        await Assertions.Expect(demo.Locator("mark")).ToHaveCountAsync(2);
        await Assertions.Expect(demo.Locator("output")).ToHaveTextAsync("Mel");
        Assert.Equal(0, exposed);
    }

    [Fact]
    public async Task Scroll_ZoomedChoiceContainerSL58_KeepsPanelAlignedAfterResize()
    {
        await using var context = await fixture.CreateContextAsync(width: 1280, height: 850);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var grid = page.GetByTestId("channel-grid").First;
        await grid.EvaluateAsync("el => el.scrollIntoView({ block: 'center' })");
        await grid.GetByRole(AriaRole.Combobox).First.ClickAsync();
        var panel = grid.Locator(".omni-popover:popover-open");
        await Assertions.Expect(panel).ToBeVisibleAsync();
        // Opening rerenders the grid. Apply the scroll fixture to its current DOM.
        await grid.EvaluateAsync("""
            el => {
                Object.assign(el.style, { display: 'block', height: '140px', overflow: 'auto', zoom: '1.25' });
                el.firstElementChild.style.marginBottom = '180px';
            }
            """);
        await page.SetViewportSizeAsync(1180, 810);
        // Setting scrollTop before the scroll range exists silently clamps it to zero.
        await page.WaitForFunctionAsync("""
            () => {
                const el = document.querySelector('[data-testid=channel-grid]');
                return el.clientHeight === 140 && el.scrollHeight > el.clientHeight + 30;
            }
            """);
        await grid.EvaluateAsync("""
            el => {
                el.scrollIntoView({ block: 'center', behavior: 'instant' });
                el.scrollTop = 24;
            }
            """);
        await page.WaitForFunctionAsync("""
            () => {
                const grid = document.querySelector('[data-testid=channel-grid]');
                const panel = grid.querySelector('.omni-popover:popover-open');
                if (!panel || grid.scrollTop < 20) return false;
                const rect = panel.getBoundingClientRect();
                const anchor = panel.parentElement.getBoundingClientRect();
                const gap = Math.min(Math.abs(rect.top - anchor.bottom), Math.abs(rect.bottom - anchor.top));
                return gap <= 6 && rect.left >= 0 && rect.right <= innerWidth &&
                    rect.left < anchor.right && rect.right > anchor.left;
            }
            """, null, new() { Timeout = 3000 });
    }

    [Fact]
    public async Task Dispose_DetachedChoicePanelsSL59_ReleasesAllResizeObservers()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var remaining = await page.EvaluateAsync<int>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-overlay.js', document.baseURI));
                const original = window.ResizeObserver;
                const tracked = new Set();
                window.ResizeObserver = class extends original {
                    observe(node, options) {
                        if (node.hasAttribute('data-test-wrap')) tracked.add(this);
                        super.observe(node, options);
                    }
                    disconnect() { tracked.delete(this); super.disconnect(); }
                };
                try {
                    for (let n = 0; n < 200; n++) {
                        const root = document.createElement('div');
                        root.dataset.omniTopLayer = 'choice-list';
                        const wrap = root.appendChild(document.createElement('span'));
                        wrap.dataset.testWrap = '';
                        wrap.appendChild(document.createElement('div')).className = 'omni-popover';
                        document.body.appendChild(root);
                        invoke('popoverRegister', [wrap]);
                        if (n % 2 === 0) invoke('popoverUnregister', [wrap]);
                        root.remove();
                    }
                    if (tracked.size !== 100) throw new Error('Expected 100 pending registrations');
                    await new Promise(requestAnimationFrame);
                    return tracked.size;
                } finally { window.ResizeObserver = original; }
            }
            """);
        Assert.Equal(0, remaining);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Open_LateChoiceRegistrationSL60_OnlyMovesFocusIfTriggerStillOwnsIt(bool leave)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/select");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var focused = await page.EvaluateAsync<bool>("""
            async leave => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-inputs.js', document.baseURI));
                const root = document.createElement('div');
                root.className = 'omni-multiselect';
                root.dataset.omniTopLayer = 'choice-list';
                const wrap = root.appendChild(document.createElement('span'));
                wrap.className = 'omni-popover-wrap';
                const trigger = wrap.appendChild(document.createElement('button'));
                trigger.className = 'omni-multiselect-trigger';
                const other = root.appendChild(document.createElement('button'));
                document.body.appendChild(root);
                const keys = invoke('mountChoiceKeys', [root]);
                try {
                    trigger.focus();
                    trigger.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
                    const panel = wrap.appendChild(document.createElement('div'));
                    panel.className = 'omni-popover';
                    const input = panel.appendChild(document.createElement('input'));
                    input.setAttribute('role', 'listbox');
                    await new Promise(requestAnimationFrame);
                    if (document.activeElement !== trigger) return false;
                    if (leave) other.focus();
                    panel.setAttribute('popover', 'manual');
                    panel.showPopover();
                    await new Promise(requestAnimationFrame);
                    return document.activeElement === (leave ? other : input);
                } finally {
                    keys.dispose();
                    root.remove();
                }
            }
            """, leave);
        Assert.True(focused);
    }
}
