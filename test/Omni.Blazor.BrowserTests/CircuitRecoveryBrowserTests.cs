using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class CircuitRecoveryBrowserTests(BrowserFixture fixture)
{
    private bool IsServer => !fixture.ServesPreparedSite &&
        !string.Equals(Environment.GetEnvironmentVariable("OMNI_BROWSER_HOST"), "wasm", StringComparison.OrdinalIgnoreCase);

    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        if (!IsServer) Assert.Skip("Requires a Blazor Server circuit.");
        var page = await context.NewPageAsync();
        await page.AddInitScriptAsync("""
            const NativeSocket = window.WebSocket;
            window.WebSocket = class extends NativeSocket {
                constructor(...args) {
                    super(...args);
                    if (new URL(this.url).pathname.endsWith('/_blazor')) window.circuitSocket = this;
                }
            };
            """);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }

    private static async Task InterruptAsync(IPage page)
    {
        await page.EvaluateAsync("""
            () => {
                window.firstSocket = window.circuitSocket;
                if (firstSocket.readyState !== WebSocket.OPEN) throw Error('Circuit is not open');
                firstSocket.close(4001, 'Test connection interruption');
            }
            """);
        await using var reopened = await page.WaitForFunctionAsync("""
            () => window.firstSocket && firstSocket !== window.circuitSocket &&
                circuitSocket.readyState === WebSocket.OPEN &&
                document.getElementById('components-reconnect-modal')?.style.display === 'none'
            """, null, new() { Timeout = 15000 });
    }

    [Fact]
    public async Task Reconnect_ValidationInProgress_ShowsOneConfirmation()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "form-validation");
        var form = page.Locator("form:has(#formvalidation-asyncmodel-username)");
        await form.Locator("#formvalidation-asyncmodel-username").FillAsync("teste_reconexao");
        var save = form.GetByRole(AriaRole.Button, new() { Name = "Salvar", Exact = true });
        await save.ClickAsync();
        await Expect(form.GetByRole(AriaRole.Button, new() { Name = "Verificando..." })).ToBeDisabledAsync();
        await InterruptAsync(page);
        await Expect(save).ToBeEnabledAsync();
        await Expect(page.GetByText("Conta criada", new() { Exact = true })).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task Reconnect_RemoteSearch_ResumesAndAcceptsAnotherQuery()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "data-grid-form");
        var provider = page.GetByTestId("data-grid-form-provider");
        await Expect(provider.GetByText("Alice Provider", new() { Exact = true })).ToBeVisibleAsync();
        var search = provider.Locator(".omni-grid-search input");
        await search.FillAsync("Bruno");
        await Expect(provider.Locator(".omni-grid")).ToHaveAttributeAsync("aria-busy", "true");
        await InterruptAsync(page);
        var rows = provider.Locator("tbody tr");
        await Expect(rows).ToHaveCountAsync(1);
        await Expect(rows).ToContainTextAsync("Bruno Provider");
        await search.FillAsync("Carla");
        await Expect(rows).ToContainTextAsync("Carla Provider");
    }

    [Fact]
    public async Task Reconnect_ActiveCellEditor_PreservesTextAndAcceptsCommit()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "datagrid");
        var plan = page.GetByTestId("stock-plan");
        await plan.GetByLabel("Edição em lote").CheckAsync();
        await Expect(plan.GetByText("Confirmar lote")).ToBeVisibleAsync();
        var cell = plan.Locator("td[data-range-row='0'][data-range-column='1']");
        await cell.ClickAsync();
        await Expect(cell).ToHaveAttributeAsync("aria-selected", "true");
        await plan.Locator(".omni-grid-scroller").PressAsync("F2");
        var editor = cell.Locator("input");
        await editor.FillAsync("123");
        await InterruptAsync(page);
        await Expect(editor).ToHaveValueAsync("123");
        await editor.PressAsync("Enter");
        await Expect(cell).ToHaveAttributeAsync("data-draft", "true");
        await Expect(cell).ToContainTextAsync("123");
    }
}
