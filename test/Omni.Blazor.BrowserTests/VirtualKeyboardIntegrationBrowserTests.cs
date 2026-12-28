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

    [Fact]
    public async Task Schedule_SwitchFromTimeToCalendars_CommitsHourAndLeavesCalendarsUnobstructed()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var section = page.GetByTestId("vk-schedule");
        var hour = section.Locator(".omni-numeric-input").First;
        var digit = section.Locator("[data-vk-text='8']:visible").First;
        var output = section.Locator("[data-schedule]");
        await hour.ClickAsync();
        await hour.SelectTextAsync();
        await digit.ClickAsync();
        await section.Locator("#vk-date").ClickAsync();
        await Expect(digit).ToHaveCountAsync(0);
        var days = page.Locator(":popover-open .omni-calendar-day:not(.omni-calendar-day-out):visible");
        await days.Nth(4).ClickAsync();
        await Expect(output).ToHaveTextAsync("5 | – | 08:30");
        await hour.ClickAsync();
        await Expect(digit).ToBeVisibleAsync();
        await section.Locator(".omni-daterange-input").ClickAsync();
        await Expect(digit).ToHaveCountAsync(0);
        await days.Nth(6).ClickAsync();
        await days.Nth(9).ClickAsync();
        await Expect(output).ToHaveTextAsync("5 | 7 – 10 | 08:30");
    }

    [Fact]
    public async Task Rotate_DockedKeyboard_KeepsFieldAndPanelVisibleWithoutLosingInput()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 390, height: 844);
        var page = await OpenAsync(context);
        var field = page.Locator("#vk-reference");
        await field.TapAsync();
        var form = page.GetByTestId("vk-form");
        var key = form.Locator("[data-vk-text=a]:visible");
        await key.TapAsync();
        foreach (var (width, height) in new[] { (844, 390), (390, 844) })
        {
            await page.SetViewportSizeAsync(width, height);
            await page.WaitForFunctionAsync("""
                () => {
                    const input = document.querySelector('#vk-reference').getBoundingClientRect();
                    const panel = document.querySelector('[data-testid=vk-form] [data-open]').getBoundingClientRect();
                    return input.top >= 0 && input.bottom <= panel.top && panel.width > 0 &&
                        panel.left >= 0 && panel.right <= innerWidth && panel.bottom <= innerHeight;
                }
                """, null, new() { Timeout = 5000 });
            await Expect(field).ToBeFocusedAsync();
            await key.TapAsync();
        }
        await Expect(field).ToHaveValueAsync("aaa");
    }
}
