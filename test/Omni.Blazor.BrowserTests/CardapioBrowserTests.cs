using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class CardapioBrowserTests(BrowserFixture fixture)
{
    private async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/cardapio");
        await Expect(page.Locator(".omni-cd-frame")).ToHaveAttributeAsync("data-interactive", "true");
        return page;
    }

    [Theory]
    [InlineData(390, "dark")]
    [InlineData(1280, "light")]
    public async Task Menu_SearchAndCategory_FiltersAndRestoresProducts(int width, string theme)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        await page.SetViewportSizeAsync(width, 850);
        await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
        var search = page.GetByLabel("Buscar no cardápio");
        await search.FillAsync("brocolis");
        var products = page.Locator(".omni-cd-itemrow");
        await Expect(products).ToHaveCountAsync(1);
        await Expect(products).ToContainTextAsync("Brócolis");
        await page.GetByRole(AriaRole.Button, new() { Name = "Bebidas" }).ClickAsync();
        await Expect(page.GetByText("Nenhum produto encontrado.")).ToBeVisibleAsync();
        await search.FillAsync("");
        await Expect(products).ToHaveCountAsync(4);
        await search.FillAsync("agua");
        await Expect(products).ToHaveCountAsync(1);
        Assert.True(await products.EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth + 1"));
    }

    [Fact]
    public async Task Pizza_TwoFlavorsAndCrust_ChargesHighestPriceAndAppliesCoupon()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        await page.GetByLabel("Buscar no cardápio").FillAsync("calabresa");
        await Expect(page.Locator(".omni-cd-itemrow")).ToHaveCountAsync(1);
        await page.Locator(".omni-cd-itemrow").PressAsync("Enter");
        await page.Locator(".omni-cd-size-card").First.PressAsync("Space");
        var next = page.Locator(".omni-cd-bottombar .omni-cd-btn");
        await next.ClickAsync();
        await Expect(page.Locator(".omni-cd-flavor-on")).ToContainTextAsync("Calabresa");
        var filter = page.GetByLabel("Buscar sabor");
        await filter.FillAsync(" brocolis ");
        await Expect(page.Locator(".omni-cd-flavor")).ToHaveCountAsync(1);
        await Expect(page.Locator(".omni-cd-flavor")).ToContainTextAsync("Brócolis");
        await filter.FillAsync("");
        await page.Locator(".omni-cd-flavor").Filter(new() { HasText = "4 Queijos" }).ClickAsync();
        await Expect(page.Locator(".omni-cd-flavor-on")).ToHaveCountAsync(2);
        await Expect(page.Locator(".omni-cd-flavor-disabled").First).ToBeDisabledAsync();
        await Expect(next).ToContainTextAsync("74,00");
        await next.ClickAsync();
        await page.Locator(".omni-cd-borda").Filter(new() { HasText = "Cheddar" }).ClickAsync();
        await page.GetByLabel("Observações").FillAsync("Sem cebola");
        await Expect(next).ToContainTextAsync("84,00");
        await next.ClickAsync();
        await Expect(page.Locator(".omni-cd-cart-item-obs")).ToContainTextAsync("Sem cebola");
        var total = page.Locator(".omni-cd-totals-total");
        await Expect(total).ToContainTextAsync("92,00");
        await page.GetByLabel("Cupom", new() { Exact = true }).FillAsync(" pizza10 ");
        await Expect(total).ToContainTextAsync("83,60");
        await page.Locator(".omni-cd-dmode").Nth(1).ClickAsync();
        await Expect(total).ToContainTextAsync("75,60");
        await page.Locator(".omni-cd-cart-item-foot button").Last.ClickAsync();
        await Expect(total).ToContainTextAsync("151,20");
        await page.GetByLabel("Cupom", new() { Exact = true }).FillAsync("outro");
        await Expect(total).ToContainTextAsync("168,00");
        await next.ClickAsync();
        await Expect(page.GetByText("Finalizar demonstração")).ToBeVisibleAsync();
        await page.Locator("[data-omni-cancel]").ClickAsync();
        await page.Locator(".omni-cd-cart-trash").ClickAsync();
        await Expect(page.Locator(".omni-cd-cart-item")).ToHaveCountAsync(0);
        await Expect(next).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Drinks_ConfirmSimulation_ClearsCart()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var drink = page.Locator("button:has(.omni-cd-thumb-drink)").First;
        await drink.ClickAsync();
        await drink.ClickAsync();
        await page.Locator(".omni-cd-cart-bar").ClickAsync();
        await Expect(page.Locator(".omni-cd-cart-item")).ToHaveCountAsync(1);
        await Expect(page.Locator(".omni-cd-totals-total")).ToContainTextAsync("36,00");
        await page.Locator(".omni-cd-bottombar .omni-cd-btn").ClickAsync();
        await page.Locator("[data-omni-default]").ClickAsync();
        await Expect(drink).ToBeVisibleAsync();
        await Expect(page.Locator(".omni-cd-cart-bar")).ToHaveCountAsync(0);
    }
}
