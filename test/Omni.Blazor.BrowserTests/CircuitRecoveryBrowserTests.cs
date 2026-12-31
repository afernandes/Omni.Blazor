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
        await WaitForRecoveryAsync(page);
    }

    private static async Task WaitForRecoveryAsync(IPage page)
    {
        await using var reopened = await page.WaitForFunctionAsync("""
            () => window.firstSocket && firstSocket !== window.circuitSocket &&
                circuitSocket.readyState === WebSocket.OPEN &&
                document.getElementById('components-reconnect-modal')?.style.display === 'none'
            """, null, new() { Timeout = 15000 });
    }

    [Fact]
    public async Task Reconnect_CircuitoPerdido_NaoReenviaRascunhoEPermiteNovaEdicao()
    {
        if (!IsServer) Assert.Skip("Requires a Blazor Server circuit.");
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        int port;
        var provider = page.GetByTestId("data-grid-form-provider");
        var add = provider.GetByRole(AriaRole.Button, new() { Name = "Adicionar", Exact = true });
        var editor = provider.GetByRole(AriaRole.Dialog, new() { Name = "Novo cliente" });
        var name = editor.GetByRole(AriaRole.Textbox, new() { Name = "Nome" });
        await using (var original = new BrowserFixture())
        {
            await original.StartCircuitHostAsync();
            port = new Uri(original.BaseUrl).Port;
            await page.GotoAsync($"{original.BaseUrl}/showcase/data-grid-form");
            await BrowserFixture.WaitForNavigationFocusAsync(page);
            await add.ClickAsync();
            await name.FillAsync("Rascunho sem envio");
            await Expect(name).ToHaveValueAsync("Rascunho sem envio");
            await page.EvaluateAsync("window.originalDocument = true");
        }

        await using var replacement = new BrowserFixture();
        await replacement.StartCircuitHostAsync(port);
        await using var reloaded = await page.WaitForFunctionAsync(
            "() => !window.originalDocument && document.readyState === 'complete'", null, new() { Timeout = 45000 });
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(provider.GetByText("Alice Provider", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(editor).ToHaveCountAsync(0);
        await Expect(provider.GetByText("Rascunho sem envio")).ToHaveCountAsync(0);
        await add.ClickAsync();
        await Expect(name).ToHaveValueAsync("");
        await name.FillAsync("Novo rascunho");
        await Expect(name).ToHaveValueAsync("Novo rascunho");
    }

    [Fact]
    public async Task Reconnect_PendingConfirmation_PreservesOneDialogAndRestoresTrigger()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "dialog");
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "Confirmar simples", Exact = true });
        await trigger.PressAsync("Enter");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Confirmar", Exact = true });
        await Expect(dialog.Locator(":focus")).ToHaveCountAsync(1);
        await InterruptAsync(page);

        await Expect(dialog).ToHaveCountAsync(1);
        await Expect(dialog.Locator(":focus")).ToHaveCountAsync(1);
        await page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-busy", "false");
        await trigger.PressAsync("Enter");
        await Expect(dialog).ToHaveCountAsync(1);
        await dialog.Locator("[data-omni-default]").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Reconnect_ProviderEditorAndPendingSave_PreservesDraftAndCreatesOneRow()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "data-grid-form");
        var provider = page.GetByTestId("data-grid-form-provider");
        await Expect(provider.GetByText("Alice Provider", new() { Exact = true })).ToBeVisibleAsync();
        await provider.GetByRole(AriaRole.Button, new() { Name = "Adicionar", Exact = true }).ClickAsync();
        var editor = provider.GetByRole(AriaRole.Dialog, new() { Name = "Novo cliente" });
        var name = editor.GetByRole(AriaRole.Textbox, new() { Name = "Nome" });
        var email = editor.GetByRole(AriaRole.Textbox, new() { Name = "E-mail" });
        await name.FillAsync("Cliente reconectado");
        await email.FillAsync("reconexao@exemplo.com");
        // Require a server round trip after the inputs. DOM values alone do not imply delivery.
        await editor.GetByRole(AriaRole.Button, new() { Name = "Cancelar", Exact = true }).ClickAsync();
        var discard = provider.GetByRole(AriaRole.Alertdialog);
        await discard.GetByRole(AriaRole.Button, new() { Name = "Continuar editando" }).ClickAsync();
        await Expect(discard).ToHaveCountAsync(0);
        await InterruptAsync(page);
        await Expect(name).ToHaveValueAsync("Cliente reconectado");
        await Expect(email).ToHaveValueAsync("reconexao@exemplo.com");

        // The click itself sets aria-busy before validation. Loading is bound to the active save.
        var save = editor.GetByRole(AriaRole.Button, new() { Name = "Salvar", Exact = true });
        await save.EvaluateAsync("""
            button => {
                window.firstSocket = window.circuitSocket;
                if (firstSocket.readyState !== WebSocket.OPEN) throw Error('Circuit is not open');
                const observer = new MutationObserver(() => {
                    if (!button.classList.contains('omni-btn-loading') || !button.disabled) return;
                    observer.disconnect();
                    firstSocket.close(4001, 'Interrupt pending save');
                });
                observer.observe(button, { attributes: true, attributeFilter: ['class', 'disabled'] });
            }
            """);
        await save.ClickAsync();
        await WaitForRecoveryAsync(page);
        await Expect(editor).ToHaveCountAsync(0);
        var rows = provider.Locator("tbody tr").Filter(new() { HasTextString = "Cliente reconectado" });
        await Expect(rows).ToHaveCountAsync(1);
        await provider.Locator(".omni-grid-search input").FillAsync("Cliente reconectado");
        await Expect(provider.Locator("tbody tr")).ToHaveCountAsync(1);
        await Expect(rows).ToHaveCountAsync(1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Reconnect_ValidationInProgress_ShowsOneConfirmation(bool initiallyTaken)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "form-validation");
        var form = page.Locator("form:has(#formvalidation-asyncmodel-username)");
        var username = form.Locator("#formvalidation-asyncmodel-username");
        await username.FillAsync(initiallyTaken ? "admin" : "teste_reconexao");
        var save = form.GetByRole(AriaRole.Button, new() { Name = "Salvar", Exact = true });
        // Disconnect during the brief validation state, independent of Playwright polling latency.
        // Record transient confirmations even when the reconnect UI outlives the toast.
        await save.EvaluateAsync("""
            button => {
                window.confirmations = new Set();
                window.watchToasts = new MutationObserver(() => {
                    for (const title of document.querySelectorAll('.omni-toast-summary')) {
                        if (title.textContent.trim() === 'Conta criada') confirmations.add(title);
                    }
                });
                watchToasts.observe(document.body, { childList: true, subtree: true, characterData: true });
                const busy = new MutationObserver(() => {
                    if (!button.disabled || !button.textContent.includes('Verificando...')) return;
                    busy.disconnect();
                    window.firstSocket = window.circuitSocket;
                    if (firstSocket.readyState !== WebSocket.OPEN) throw Error('Circuit is not open');
                    firstSocket.close(4001, 'Interrupt pending validation');
                });
                busy.observe(button, { attributes: true, childList: true, subtree: true, characterData: true });
            }
            """);
        await save.ClickAsync();
        await WaitForRecoveryAsync(page);
        await Expect(save).ToBeEnabledAsync();
        if (initiallyTaken)
        {
            await Expect(username).ToHaveValueAsync("admin");
            await Expect(form.GetByText("já está em uso.").First).ToBeVisibleAsync();
            Assert.Equal(0, await page.EvaluateAsync<int>("confirmations.size"));
            await username.FillAsync("teste_corrigido");
            await save.ClickAsync();
        }
        await using var shown = await page.WaitForFunctionAsync("() => confirmations.size > 0", null, new() { Timeout = 5000 });
        await Expect(page.GetByText("Conta criada", new() { Exact = true })).ToHaveCountAsync(0, new() { Timeout = 15000 });
        Assert.Equal(1, await page.EvaluateAsync<int>("() => { watchToasts.disconnect(); return confirmations.size; }"));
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

    [Fact]
    public async Task VirtualKeyboard_BufferedBurstAndReconnect_PreservesModelAndSingleDelivery()
    {
        if (!IsServer) Assert.Skip("Requires a Blazor Server circuit.");
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "virtual-keyboard");
        var scope = page.Locator(".omni-vkb-scope").First;
        var field = scope.Locator("input").First;
        await field.FocusAsync();
        const string burst = "teclado123teclado456";
        // Hold outbound WebSocket frames until all edits have been applied locally.
        // This creates a deterministic backlog without depending on machine timing.
        var local = await scope.EvaluateAsync<string>("""
            async (root, text) => {
                const socket = window.circuitSocket;
                const send = socket.send;
                const queue = [];
                socket.send = data => queue.push(data);
                try {
                    for (const ch of text) {
                        root.querySelector('[data-vk-pad=text] [data-vk-text="' + ch + '"]').click();
                    }
                    // SignalR schedules its writes asynchronously after dispatch.
                    const deadline = performance.now() + 3000;
                    while (!queue.length && performance.now() < deadline)
                        await new Promise(requestAnimationFrame);
                    if (!queue.length) throw Error('No pending circuit messages');
                    return root.querySelector('input').value;
                } finally {
                    socket.send = send;
                    for (const data of queue) send.call(socket, data);
                }
            }
            """, burst);
        Assert.Equal(burst, local);
        var model = scope.Locator("[data-vk-name]");
        await Expect(model).ToHaveTextAsync(burst);
        await Expect(field).ToHaveValueAsync(burst);
        await InterruptAsync(page);
        await Expect(model).ToHaveTextAsync(burst);
        await Expect(field).ToHaveValueAsync(burst);

        // A restored focus can also restore a selection. Exercise both edit intents explicitly.
        var key = scope.Locator("[data-vk-text=z]:visible");
        await field.PressAsync("End");
        await key.ClickAsync();
        await Expect(model).ToHaveTextAsync(burst + "z");
        await Expect(field).ToHaveValueAsync(burst + "z");

        await field.SelectTextAsync();
        await key.ClickAsync();
        await Expect(model).ToHaveTextAsync("z");
        await Expect(field).ToHaveValueAsync("z");
    }
}
