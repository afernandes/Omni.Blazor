using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class PdvBrowserTests(BrowserFixture fixture)
{
    private async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/pdv");
        await Expect(page.Locator(".omni-pdv-page")).ToHaveAttributeAsync("data-interactive", "true");
        await Expect(page.Locator(".omni-pdv-page select")).ToHaveCountAsync(0);
        await Expect(page.Locator(".omni-pdv-mode-icon.omni-btn")).ToHaveCountAsync(5);
        return page;
    }

    private static async Task SelectModeAsync(IPage page, string mode)
    {
        var button = page.Locator(".omni-pdv-mode-icons")
            .GetByRole(AriaRole.Button, new() { Name = mode, Exact = true });
        await button.PressAsync("Enter");
        await Expect(button).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(page.Locator(".omni-pdv-mode-icon[aria-pressed=true]")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task Delivery_EditAndClearHood_RecalculatesFeeAndKeepsAddress()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var total = page.Locator(".omni-pdv-footer-total-value");
        var hood = page.Locator("#pdv-bairro");
        await Expect(total).ToContainTextAsync("61,00");
        await Expect(hood).ToContainTextAsync("Vila Madalena");
        await page.GetByLabel("CEP", new() { Exact = true }).FillAsync("01001-000");
        await page.GetByLabel("Endereço", new() { Exact = true }).FillAsync("Praça da Sé");
        await page.GetByLabel("Número do endereço").FillAsync("12A");
        var toggle = page.Locator(".omni-pdv-deliv-comp-btn");
        await toggle.ClickAsync();
        var complement = page.GetByLabel("Complemento", new() { Exact = true });
        await complement.FillAsync("Sala 2");
        await toggle.ClickAsync();
        await Expect(complement).ToHaveCountAsync(0);
        await toggle.ClickAsync();
        await Expect(complement).ToHaveValueAsync("Sala 2");

        await hood.ChooseAsync("Perdizes · R$ 9,00 · 35 min");
        await Expect(total).ToContainTextAsync("62,00");
        await SelectModeAsync(page, "Delivery");
        await Expect(page.Locator("#pdv-cep")).ToHaveValueAsync("01001-000");
        await Expect(hood).ToContainTextAsync("Perdizes");
        await page.Locator(".omni-pdv-mode-details .omni-input-clear").ClickAsync();
        await Expect(hood).ToContainTextAsync("Selecione o bairro");
        await Expect(total).ToContainTextAsync("53,00");
        await Expect(page.GetByLabel("Endereço", new() { Exact = true })).ToHaveValueAsync("Praça da Sé");
        await Expect(page.GetByLabel("Número do endereço")).ToHaveValueAsync("12A");
    }

    [Fact]
    public async Task Mode_ChangeServiceAndPickup_ResetsOnlyContextualFields()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var total = page.Locator(".omni-pdv-footer-total-value");
        await page.GetByLabel("Identificação do pedido").FillAsync("Senha 42");
        await page.GetByLabel("Buscar produto").FillAsync("101/102");
        await SelectModeAsync(page, "Mesa");
        await Expect(total).ToContainTextAsync("59,80");
        var table = page.GetByLabel("Número da mesa");
        await table.FillAsync("102");
        await table.BlurAsync();
        await Expect(table).ToHaveValueAsync("99");
        var waiter = page.Locator("#pdv-garcom");
        await waiter.ChooseAsync("Ana P.");
        await SelectModeAsync(page, "Mesa");
        await Expect(waiter).ToContainTextAsync("Ana P.");
        await Expect(table).ToHaveValueAsync("99");
        await page.Locator(".omni-pdv-mode-details .omni-input-clear").ClickAsync();
        await Expect(waiter).ToContainTextAsync("Escolha o garçom");
        await SelectModeAsync(page, "Comanda");
        var tab = page.GetByLabel("Número da comanda");
        await tab.FillAsync("1000");
        await tab.BlurAsync();
        await Expect(tab).ToHaveValueAsync("999");
        await tab.FillAsync("0");
        await tab.BlurAsync();
        await Expect(tab).ToHaveValueAsync("1");
        await tab.FillAsync("");
        await tab.BlurAsync();
        await Expect(tab).ToHaveValueAsync("");
        await SelectModeAsync(page, "Retirada");
        await page.GetByLabel("Nome para retirada").FillAsync("Maria");
        await SelectModeAsync(page, "Balcão");
        await Expect(page.Locator(".omni-pdv-mode-details input")).ToHaveCountAsync(0);
        await Expect(total).ToContainTextAsync("53,00");
        await SelectModeAsync(page, "Retirada");
        await Expect(page.GetByLabel("Nome para retirada")).ToHaveValueAsync("");
        await SelectModeAsync(page, "Mesa");
        await Expect(table).ToHaveValueAsync("");
        await SelectModeAsync(page, "Delivery");
        await Expect(page.Locator("#pdv-bairro")).ToContainTextAsync("Selecione o bairro");
        await Expect(page.GetByLabel("Identificação do pedido")).ToHaveValueAsync("Senha 42");
        await Expect(page.GetByLabel("Buscar produto")).ToHaveValueAsync("101/102");
    }

    [Fact]
    public async Task Cart_CancelCheckoutAndRemoveItem_DisablesCheckout()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var finish = page.Locator(".omni-pdv-footer-finish");
        await finish.ClickAsync();
        await Expect(page.GetByText("Finalizar pedido", new() { Exact = true })).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(page.GetByText("Finalizar pedido", new() { Exact = true })).ToHaveCountAsync(0);
        await page.Locator(".omni-pdv-cust-x").ClickAsync();
        await Expect(page.Locator(".omni-pdv-cust-search input")).ToBeVisibleAsync();
        await page.Locator(".omni-pdv-cart-row-x").ClickAsync();
        await Expect(finish).ToBeDisabledAsync();
        await Expect(page.Locator(".omni-pdv-cart-row")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Layout_NarrowScreen_SelectsRemainReachableAndOrderCanBeCleared()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        await page.SetViewportSizeAsync(360, 800);
        await page.Locator("#pdv-bairro").ChooseAsync("Perdizes · R$ 9,00 · 35 min");
        await SelectModeAsync(page, "Mesa");
        await page.Locator("#pdv-garcom").ChooseAsync("Letícia O.");
        var panel = page.Locator(".omni-pdv-page");
        Assert.True(await panel.EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth"));
        await page.Locator(".omni-pdv-items-action").Filter(new() { HasText = "Limpar" }).ClickAsync();
        await Expect(page.Locator(".omni-pdv-footer-finish")).ToBeDisabledAsync();
        await Expect(page.Locator(".omni-pdv-mode-icon[aria-pressed=true]")).ToHaveTextAsync("Balcão");
        await Expect(page.Locator(".omni-pdv-cart-empty-state")).ToBeVisibleAsync();
    }
}
