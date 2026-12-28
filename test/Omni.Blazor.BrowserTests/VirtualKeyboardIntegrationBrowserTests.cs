using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class VirtualKeyboardIntegrationBrowserTests(BrowserFixture fixture)
{
    private async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/virtual-keyboard");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByText("Iniciar atendimento", new() { Exact = true }).ClickAsync();
        await page.GetByTestId("vk-grid").WaitForAsync();
        return page;
    }

    [Fact]
    public async Task Edit_CellThenRow_CommitsOnlyActiveEditorsAndDiscardsCancellation()
    {
        await using var context = await fixture.CreateContextAsync();
        var grid = (await OpenAsync(context)).GetByTestId("vk-grid");
        var body = grid.Locator("tbody");
        var actions = body.Locator(".omni-grid-edit-actions button");
        var field = body.Locator("input");
        var result = grid.Locator("[data-vk-stock]");
        await body.Locator("button[aria-label$='Produto']").ClickAsync();
        await Expect(field).ToHaveCountAsync(1);
        await field.FillAsync("descartar");
        await actions.Last.ClickAsync();
        await body.Locator("button[aria-label$='Lote']").ClickAsync();
        await Expect(field).ToHaveCountAsync(1);
        await field.FocusAsync();
        await field.SelectTextAsync();
        await grid.Locator("[data-vk-text=b]:visible").ClickAsync();
        await actions.First.ClickAsync();
        await Expect(result).ToHaveTextAsync("Café | b");
        await grid.GetByText("Editar linha inteira").ClickAsync();
        await actions.First.ClickAsync();
        await Expect(field).ToHaveCountAsync(2);
        await field.First.FocusAsync();
        await field.First.SelectTextAsync();
        await grid.Locator("[data-vk-text=c]:visible").ClickAsync();
        await grid.Locator("[data-vk-action=Next]").ClickAsync();
        await Expect(field.Last).ToBeFocusedAsync();
        await field.Last.SelectTextAsync();
        await grid.Locator("[data-vk-text=d]:visible").ClickAsync();
        await actions.First.ClickAsync();
        await Expect(result).ToHaveTextAsync("c | d");
    }

    [Fact]
    public async Task Submit_RequiredThenUnavailable_OnlyConfirmsCorrectedReference()
    {
        await using var context = await fixture.CreateContextAsync();
        var form = (await OpenAsync(context)).GetByTestId("vk-form");
        var submit = form.GetByText("Validar referência");
        var input = form.Locator("#vk-reference");
        var result = form.Locator("[data-confirmed]");
        await submit.ClickAsync();
        await Expect(form.GetByText("Informe a referência.").First).ToBeVisibleAsync();
        await input.ClickAsync();
        await form.Locator("[data-vk-text=x]:visible").ClickAsync();
        await submit.ClickAsync();
        await Expect(form.GetByText("Referência indisponível.", new() { Exact = true }).First).ToBeVisibleAsync();
        await Expect(result).ToBeEmptyAsync();
        await input.FocusAsync();
        await input.SelectTextAsync();
        await form.Locator("[data-vk-text=a]:visible").ClickAsync();
        await submit.ClickAsync();
        await Expect(result).ToHaveTextAsync("a");
        await Expect(form.GetByText("Referência indisponível.", new() { Exact = true })).ToHaveCountAsync(0);
    }
}
