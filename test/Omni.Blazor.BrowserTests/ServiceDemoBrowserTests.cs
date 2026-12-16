using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ServiceDemoBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Waiter_SearchAndSend_SeparatesTablesAndPreservesSubmittedLines()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/garcom");
        await Expect(page.Locator(".omni-gx-body")).ToHaveAttributeAsync("data-interactive", "true");
        var search = page.GetByLabel("Buscar mesa ou comanda");
        await search.FillAsync("zzzz000");
        await Expect(page.Locator(".omni-gx-mesa")).ToHaveCountAsync(0);
        await search.FillAsync("0241");
        await Expect(page.Locator(".omni-gx-mesa")).ToHaveCountAsync(1);
        await page.Locator(".omni-gx-mesa").PressAsync("Enter");
        await Expect(page.Locator(".omni-gx-mesa-head h1")).ToHaveTextAsync("Mesa 01");
        await page.Locator(".omni-gx-pax button").Last.ClickAsync();
        await Expect(page.Locator(".omni-gx-mesa-head-sub")).ToContainTextAsync("2 pessoas");
        await page.Locator(".omni-gx-prod").First.ClickAsync();
        await page.Locator(".omni-gx-prod").First.ClickAsync();
        await Expect(page.Locator(".omni-gx-tt-total")).ToContainTextAsync("125,18");
        await page.Locator(".omni-gx-send").PressAsync("Enter");
        await Expect(page.Locator(".omni-gx-send")).ToBeDisabledAsync();
        await search.FillAsync("0247");
        await page.Locator(".omni-gx-mesa").ClickAsync();
        await Expect(page.Locator(".omni-gx-tt-total")).ToContainTextAsync("323,84");
        await page.GetByRole(AriaRole.Button, new() { Name = "Limpar", Exact = true }).ClickAsync();
        await Expect(page.Locator(".omni-gx-line")).ToHaveCountAsync(3);
        await search.FillAsync("");
        await Expect(page.Locator(".omni-gx-mesa")).ToHaveCountAsync(12);
        await page.Locator(".omni-gx-mesa").First.ClickAsync();
        await Expect(page.Locator(".omni-gx-mesa-head h1")).ToHaveTextAsync("Mesa 01");
        await Expect(page.Locator(".omni-gx-line")).ToContainTextAsync("Enviado · simulação");
        await page.Locator(".omni-gx-cat").Last.ClickAsync();
        await Expect(page.Locator(".omni-gx-prod")).ToHaveCountAsync(2);
        await Expect(page.Locator(".omni-gx-prod-tag-veg")).ToHaveCountAsync(2);
    }

    [Fact]
    public async Task Kds_PrepareAndDeliver_MovesOrderToHistory()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/kds");
        await Expect(page.Locator(".omni-k-top")).ToHaveAttributeAsync("data-interactive", "true");
        await page.Locator(".omni-k-pill").Nth(1).ClickAsync();
        var card = page.Locator(".omni-k-card").First;
        await Expect(card).ToHaveAttributeAsync("data-status", "new");
        var id = await card.Locator(".omni-k-no").InnerTextAsync();
        await card.Locator(".omni-k-btn-prep").ClickAsync();
        await page.Locator(".omni-k-pill").Nth(2).ClickAsync();
        var selected = page.Locator(".omni-k-card").Filter(new() { HasText = id });
        await Expect(selected).ToHaveAttributeAsync("data-status", "prep");
        foreach (var item in await selected.Locator(".omni-k-item").AllAsync())
            if (await item.GetAttributeAsync("aria-pressed") == "false")
                await item.PressAsync("Space");
        await selected.Locator(".omni-k-btn-ready").ClickAsync();
        await page.Locator(".omni-k-navlink").Nth(1).ClickAsync();
        await selected.Locator(".omni-k-btn-deliver").ClickAsync();
        await Expect(selected).ToHaveCountAsync(0);
        await page.Locator(".omni-k-navlink").Last.ClickAsync();
        await Expect(selected).ToContainTextAsync("Entregue");
        await Expect(selected.Locator(".omni-k-item").First).ToBeDisabledAsync();
    }

    [Fact]
    public async Task Menu_ThemeAndProfile_UpdatesSelectionAndCloses()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/topnav");
        var trigger = page.Locator(".omni-hd-user-trigger").First;
        await Expect(page.Locator(".omni-hd-user").First).ToHaveAttributeAsync("data-interactive", "true");
        await trigger.ClickAsync();
        var menu = page.Locator(".omni-hd-user-menu");
        await menu.GetByLabel("Escuro").ClickAsync();
        await Expect(menu.GetByLabel("Escuro")).ToHaveAttributeAsync("aria-pressed", "true");
        await menu.GetByLabel("Claro").ClickAsync();
        await Expect(menu.GetByLabel("Claro")).ToHaveAttributeAsync("aria-pressed", "true");
        await menu.GetByText("Meu perfil").ClickAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
    }
}
