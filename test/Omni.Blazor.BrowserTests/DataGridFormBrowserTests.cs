using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class DataGridFormBrowserTests(BrowserFixture fixture, ITestOutputHelper output)
{
    [Fact]
    public async Task Local_crud_and_collection_grid_complete_through_the_generated_data_forms()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-grid-form");
        await page.GetByTestId("data-grid-form-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });

        var cycles = int.Parse(Environment.GetEnvironmentVariable("OMNI_CRUD_CYCLES") ?? "1",
            System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(cycles, 1, 1000);
        var session = cycles > 1 ? await context.NewCDPSessionAsync(page) : null;
        if (session is not null) await page.EvaluateAsync("() => { window.crudProbes = []; }");

        async Task TrackAsync(ILocator dialog)
        {
            if (session is not null)
                await dialog.EvaluateAsync("el => { window.crudProbes.push(new WeakRef(el)); }");
        }

        for (int cycle = 1; cycle <= cycles; cycle++)
        {
            ILocator standalone = page.GetByTestId("data-grid-form-standalone");
            await standalone.GetByRole(AriaRole.Button, new() { Name = "Adicionar", Exact = true }).ClickAsync();
            ILocator clientDialog = standalone.GetByRole(AriaRole.Dialog, new() { Name = "Novo cliente" });
            await TrackAsync(clientDialog);
            await clientDialog.GetByRole(AriaRole.Textbox, new() { Name = "Nome" }).FillAsync("Cliente browser");
            await clientDialog.GetByRole(AriaRole.Textbox, new() { Name = "E-mail" }).FillAsync("browser@exemplo.com");
            await clientDialog.GetByRole(AriaRole.Button, new() { Name = "Salvar", Exact = true }).ClickAsync();

            ILocator createdRow = standalone.Locator("tbody tr").Filter(
                new LocatorFilterOptions { HasTextString = "Cliente browser" });
            await createdRow.WaitForAsync();
            await createdRow.GetByRole(AriaRole.Button, new() { Name = "Editar", Exact = true }).ClickAsync();
            clientDialog = standalone.GetByRole(AriaRole.Dialog, new() { Name = "Editar — Cliente browser" });
            await TrackAsync(clientDialog);
            await clientDialog.GetByRole(AriaRole.Textbox, new() { Name = "Nome" }).FillAsync("Cliente browser editado");
            await clientDialog.GetByRole(AriaRole.Button, new() { Name = "Salvar", Exact = true }).ClickAsync();

            ILocator editedRow = standalone.Locator("tbody tr").Filter(
                new LocatorFilterOptions { HasTextString = "Cliente browser editado" });
            await editedRow.WaitForAsync();
            await editedRow.GetByRole(AriaRole.Button, new() { Name = "Mais ações", Exact = true }).ClickAsync();
            var actions = page.Locator(".omni-context-menu").GetByRole(AriaRole.Menuitem);
            await Assertions.Expect(actions.First).ToBeFocusedAsync();
            await page.GetByRole(AriaRole.Menuitem, new() { NameRegex = new(@"^Remover\b") }).ClickAsync();
            ILocator confirmation = standalone.GetByRole(AriaRole.Alertdialog);
            await TrackAsync(confirmation);
            await confirmation.GetByText("Excluir o cliente Cliente browser editado?").WaitForAsync();
            await confirmation.GetByRole(AriaRole.Button, new() { Name = "Confirmar", Exact = true }).ClickAsync();
            await editedRow.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

            if (session is null || (cycle % 10 != 0 && cycle != cycles)) continue;
            await session.SendAsync("HeapProfiler.collectGarbage");
            var heap = await session.SendAsync("Runtime.getHeapUsage");
            var dom = await session.SendAsync("Memory.getDOMCounters");
            var alive = await page.EvaluateAsync<int>("""
                () => (window.crudProbes = window.crudProbes.filter(ref => ref.deref())).length
                """);
            output.WriteLine($"crud cycles={cycle} alive={alive} heap={heap} dom={dom}");
            if (cycle == 10 && cycles > 10)
                await session.SendAsync("HeapProfiler.startSampling", new Dictionary<string, object>
                {
                    ["samplingInterval"] = 4096,
                    ["stackDepth"] = 12
                });
            Assert.InRange(alive, 0, 3); // Allow the last cycle, never a growing backlog.
        }
        if (session is not null)
        {
            if (cycles > 10)
            {
                var sample = await session.SendAsync("HeapProfiler.stopSampling");
                var head = sample!.Value.GetProperty("profile").GetProperty("head");
                var totals = new Dictionary<string, long>();
                CollectSamples(head, "runtime", totals);
                foreach (var (site, bytes) in totals.OrderByDescending(entry => entry.Value).Take(8))
                    output.WriteLine($"retained site={site} bytes={bytes}");
            }
            await session.DetachAsync();
        }

        ILocator collection = page.GetByTestId("data-grid-form-collection");
        await collection.GetByRole(AriaRole.Button, new() { Name = "Adicionar", Exact = true }).ClickAsync();
        ILocator editor = collection.GetByRole(AriaRole.Dialog, new() { Name = "Novo contato" });
        var type = editor.GetByRole(AriaRole.Textbox, new() { Name = "Tipo" });
        await Assertions.Expect(type).ToBeFocusedAsync();
        await type.FillAsync("E-mail");
        await editor.GetByRole(AriaRole.Textbox, new() { Name = "Contato" }).FillAsync("contato@exemplo.com");
        await editor.GetByRole(AriaRole.Button, new() { Name = "Salvar", Exact = true }).ClickAsync();
        await collection.Locator("tbody tr").Filter(
            new LocatorFilterOptions { HasTextString = "contato@exemplo.com" }).WaitForAsync();

        Assert.Empty(errors);
    }

    [Fact]
    public async Task DataGridForm_showcase_has_no_axe_violations()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-grid-form");
        await page.GetByTestId("data-grid-form-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator scope = page.GetByTestId("data-grid-form-standalone");
        await scope.WaitForAsync();

        ILocator actionsHeader = scope.Locator("thead th").Filter(
            new LocatorFilterOptions { HasTextString = "Ações" });
        Assert.Equal(1, await actionsHeader.Locator(".omni-grid-resizer").CountAsync());
        Assert.Contains("omni-grid-frozen-right", await actionsHeader.GetAttributeAsync("class") ?? string.Empty);
        Assert.Equal("sticky", await actionsHeader.EvaluateAsync<string>("element => getComputedStyle(element).position"));

        ILocator selectionCells = scope.Locator(".omni-grid-th-select, .omni-grid-td-select");
        Assert.All(await selectionCells.AllTextContentsAsync(), text =>
            Assert.True(string.IsNullOrWhiteSpace(text)));
        Assert.All(
            await selectionCells.EvaluateAllAsync<string[]>(
                "cells => cells.map(cell => getComputedStyle(cell).textOverflow)"),
            textOverflow => Assert.Equal("clip", textOverflow));
        Assert.True(await selectionCells.EvaluateAllAsync<bool>(
            "cells => cells.every(cell => {" +
            " const input = cell.querySelector(\"input[type='checkbox']\");" +
            " if (!input) return true;" +
            " const cellRect = cell.getBoundingClientRect();" +
            " const inputRect = input.getBoundingClientRect();" +
            " return inputRect.left >= cellRect.left && inputRect.right <= cellRect.right;" +
            " })"));

        AssertNoAxeViolations(await scope.RunAxe());

        var add = scope.GetByRole(AriaRole.Button, new() { Name = "Adicionar", Exact = true });
        var editor = scope.GetByRole(AriaRole.Dialog, new() { Name = "Novo cliente" });
        // Exercise both the initial editor and a fresh instance after teardown on the same page.
        for (var attempt = 0; attempt < 2; attempt++)
        {
            await add.ClickAsync();
            await Assertions.Expect(editor).ToBeVisibleAsync();
            await Assertions.Expect(editor.Locator(":focus")).ToHaveCountAsync(1);
            AssertNoAxeViolations(await editor.RunAxe());
            await editor.GetByRole(AriaRole.Button, new() { Name = "Cancelar", Exact = true }).ClickAsync();
            await Assertions.Expect(editor).ToHaveCountAsync(0);
        }

        ILocator moreActions = scope.GetByRole(AriaRole.Button, new() { Name = "Mais ações", Exact = true }).First;
        ILocator actionsMenu = page.Locator(".omni-context-menu");
        await using var focus = await page.EvaluateHandleAsync("""
            () => {
                const events = [];
                const describe = el => [el?.tagName, el?.getAttribute('role'), el?.getAttribute('aria-label'),
                    el?.closest('.omni-context-menu')?.dataset.omniMenuRevision];
                const record = e => {
                    if (events.length === 64) events.shift();
                    events.push([Math.round(performance.now()), e.type, ...describe(e.target)]);
                };
                const types = ['focusin', 'focusout', 'pointerdown', 'click', 'keydown'];
                for (const type of types) document.addEventListener(type, record, true);
                return {
                    report: () => JSON.stringify({ active: describe(document.activeElement), events }),
                    stop: () => types.forEach(type => document.removeEventListener(type, record, true))
                };
            }
            """);
        await context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true });
        string? trace = null;
        try
        {
            await moreActions.ClickAsync();
            await actionsMenu.WaitForAsync();
            Assert.Equal("true", await moreActions.GetAttributeAsync("aria-expanded"));
            var expanded = scope.Locator("button.omni-data-grid-form-more-actions[aria-expanded=true]");
            await Assertions.Expect(expanded).ToHaveCountAsync(1);
            var trigger = await moreActions.BoundingBoxAsync();
            var menu = await actionsMenu.BoundingBoxAsync();
            Assert.NotNull(trigger);
            Assert.NotNull(menu);
            Assert.True(menu.X < trigger.X + trigger.Width && menu.X + menu.Width > trigger.X &&
                        menu.Y > 4 && menu.X > 4);
            await page.WaitForFunctionAsync(
                "() => document.activeElement?.getAttribute('role') === 'menuitem'");
            Assert.Equal(
                "Arquivar",
                await page.EvaluateAsync<string>("document.activeElement?.querySelector('.omni-menu-item-label')?.textContent.trim()"));
            await page.Keyboard.PressAsync("ArrowDown");
            Assert.Equal(
                "Remover",
                await page.EvaluateAsync<string>("document.activeElement?.querySelector('.omni-menu-item-label')?.textContent.trim()"));
            await page.Keyboard.PressAsync("Escape");
            await actionsMenu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            await Assertions.Expect(moreActions).ToBeFocusedAsync();
            Assert.Equal("false", await moreActions.GetAttributeAsync("aria-expanded"));

            await moreActions.ClickAsync();
            await actionsMenu.WaitForAsync();
            await Assertions.Expect(actionsMenu.GetByRole(AriaRole.Menuitem).First).ToBeFocusedAsync();
        }
        catch
        {
            string directory = Path.Combine("TestResults", "focus");
            Directory.CreateDirectory(directory);
            trace = Path.Combine(directory, $"menu-{Guid.NewGuid():N}.zip");
            output.WriteLine(await focus.EvaluateAsync<string>("probe => probe.report()"));
            throw;
        }
        finally
        {
            await context.Tracing.StopAsync(new() { Path = trace });
            await focus.EvaluateAsync("probe => probe.stop()");
        }
        AssertNoAxeViolations(await actionsMenu.RunAxe());
        await actionsMenu.GetByRole(AriaRole.Menuitem, new() { NameRegex = new(@"^Remover\b") }).ClickAsync();
        ILocator confirmation = scope.GetByRole(AriaRole.Alertdialog);
        AssertNoAxeViolations(await confirmation.RunAxe());
        await confirmation.GetByRole(AriaRole.Button, new() { Name = "Cancelar", Exact = true }).ClickAsync();
    }

    [Fact]
    public async Task Server_provider_crud_typed_validation_and_bulk_action_are_executable()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-grid-form");
        await page.GetByTestId("data-grid-form-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator provider = page.GetByTestId("data-grid-form-provider");
        await provider.GetByText("Alice Provider", new() { Exact = true }).WaitForAsync();

        await provider.GetByRole(AriaRole.Button, new() { Name = "Adicionar", Exact = true }).ClickAsync();
        ILocator editor = provider.GetByRole(AriaRole.Dialog, new() { Name = "Novo cliente" });
        await editor.GetByRole(AriaRole.Textbox, new() { Name = "Nome" }).FillAsync("Cliente remoto");
        await editor.GetByRole(AriaRole.Textbox, new() { Name = "E-mail" }).FillAsync("remoto@exemplo.com");
        await editor.GetByRole(AriaRole.Button, new() { Name = "Salvar", Exact = true }).ClickAsync();
        await provider.Locator("tbody tr").Filter(
            new LocatorFilterOptions { HasTextString = "Cliente remoto" }).WaitForAsync();

        await provider.GetByRole(AriaRole.Button, new() { Name = "Adicionar", Exact = true }).ClickAsync();
        editor = provider.GetByRole(AriaRole.Dialog, new() { Name = "Novo cliente" });
        await editor.GetByRole(AriaRole.Textbox, new() { Name = "Nome" }).FillAsync("Alice Provider");
        await editor.GetByRole(AriaRole.Button, new() { Name = "Salvar", Exact = true }).ClickAsync();
        var rejected = editor.GetByRole(AriaRole.Textbox, new() { Name = "Nome" });
        await Assertions.Expect(editor.Locator(".omni-data-form-validation-link"))
            .ToHaveTextAsync("Já existe um cliente com este nome.");
        await Assertions.Expect(rejected).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(rejected).ToBeFocusedAsync();
        await rejected.FillAsync("Alice corrigida");
        await Assertions.Expect(editor.Locator(".omni-data-form-validation-link")).ToHaveCountAsync(0);
        await editor.GetByRole(AriaRole.Button, new() { Name = "Cancelar", Exact = true }).ClickAsync();
        ILocator discard = provider.GetByRole(AriaRole.Alertdialog, new() { Name = "Descartar alterações?" });
        await discard.GetByRole(AriaRole.Button, new() { Name = "Descartar alterações", Exact = true }).ClickAsync();

        await provider.Locator("tbody input[type='checkbox']").First.CheckAsync();
        await provider.GetByRole(AriaRole.Button, new() { Name = "Processar selecionados", Exact = true }).ClickAsync();
        ILocator bulk = provider.GetByRole(AriaRole.Alertdialog, new() { Name = "Confirmar" });
        await bulk.GetByRole(AriaRole.Button, new() { Name = "Confirmar", Exact = true }).ClickAsync();
        await provider.GetByText("1 selecionado", new() { Exact = true }).WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

        Assert.Empty(errors);
    }

    private static void AssertNoAxeViolations(AxeResult result)
    {
        Assert.True(
            result.Violations is null || !result.Violations.Any(),
            result.Violations is null
                ? string.Empty
                : string.Join(Environment.NewLine, result.Violations.Select(violation =>
                    $"{violation.Id}: {violation.HelpUrl}{Environment.NewLine}" +
                    string.Join(Environment.NewLine, violation.Nodes.Select(node =>
                        $"{node.Html}{Environment.NewLine}" +
                        string.Join(Environment.NewLine, node.Any.Concat(node.All).Concat(node.None)
                            .Select(check => check.Message)))))));
    }

    private static void CollectSamples(System.Text.Json.JsonElement node, string site, Dictionary<string, long> totals)
    {
        var frame = node.GetProperty("callFrame");
        var source = frame.GetProperty("url").GetString();
        if (Uri.TryCreate(source, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
            site = Path.GetFileName(uri.AbsolutePath) + "/" + frame.GetProperty("functionName").GetString();
        var bytes = node.GetProperty("selfSize").GetInt64();
        if (bytes > 0) totals[site] = totals.GetValueOrDefault(site) + bytes;
        foreach (var child in node.GetProperty("children").EnumerateArray())
            CollectSamples(child, site, totals);
    }
}
