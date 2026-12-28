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
}
