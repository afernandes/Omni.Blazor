using System.Collections.Concurrent;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ConcurrentInteractionBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Restaurar_TresSessoesComRascunhosDistintos_IsolaEdicoesEDescarte()
    {
        var cycles = int.TryParse(Environment.GetEnvironmentVariable("OMNI_STRESS_CYCLES"), out var requested)
            ? Math.Clamp(requested, 1, 1000) : 3;
        await Task.WhenAll(Enumerable.Range(1, 3).Select(session => ExerciseDraftAsync(session, cycles)));
    }

    private async Task ExerciseDraftAsync(int session, int cycles)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        var errors = new ConcurrentQueue<string>();
        page.PageError += (_, error) => errors.Enqueue(error);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-grid-form",
            new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.GetByTestId("data-grid-form-interactive")).ToHaveCountAsync(1);
        var scope = page.GetByTestId("data-grid-form-recovery");
        await scope.GetByRole(AriaRole.Button, new() { Name = "Experimentar recuperação" }).ClickAsync();
        var edit = scope.GetByRole(AriaRole.Button, new() { Name = "Editar" }).First;
        var input = scope.Locator("input[name='Nome']");
        var available = scope.Locator(".omni-data-grid-form-recovery");
        var recreate = scope.GetByRole(AriaRole.Button, new() { Name = "Recriar formulário" });
        await edit.ClickAsync();
        await Expect(input).ToHaveValueAsync("Ana");
        for (int cycle = 0; cycle < cycles; cycle++)
        {
            var value = $"Sessão {session} edição {cycle}";
            await input.FillAsync(value);
            await recreate.ClickAsync();
            await Expect(available).ToBeVisibleAsync();
            await Expect(input).ToHaveCountAsync(0);
            await edit.ClickAsync();
            await Expect(input).ToHaveValueAsync(value);
            await using var guarded = await page.WaitForFunctionAsync(
                "() => !window.dispatchEvent(new Event('beforeunload', { cancelable: true }))");
        }

        await recreate.ClickAsync();
        await available.GetByRole(AriaRole.Button).ClickAsync();
        await Expect(available).ToHaveCountAsync(0);
        await edit.ClickAsync();
        await Expect(input).ToHaveValueAsync("Ana");
        await using var released = await page.WaitForFunctionAsync(
            "() => window.dispatchEvent(new Event('beforeunload', { cancelable: true }))");
        Assert.Empty(errors);
    }

    [Fact]
    public async Task Interagir_TresSessoesSimultaneas_MantemFocoEEditoresIndependentes()
    {
        var cycles = int.TryParse(Environment.GetEnvironmentVariable("OMNI_STRESS_CYCLES"), out var requested)
            ? Math.Clamp(requested, 1, 1000) : 3;
        await using var dialogs = await fixture.CreateContextAsync();
        await using var popovers = await fixture.CreateContextAsync();
        await using var grids = await fixture.CreateContextAsync();
        var errors = new ConcurrentQueue<string>();

        async Task<IPage> NavigateAsync(IBrowserContext context, string route)
        {
            var page = await context.NewPageAsync();
            page.PageError += (_, message) => errors.Enqueue($"{route} — {message}");
            await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
            await BrowserFixture.WaitForNavigationFocusAsync(page);
            return page;
        }

        var pages = await Task.WhenAll(NavigateAsync(dialogs, "dialog"),
            NavigateAsync(popovers, "popover"), NavigateAsync(grids, "data-grid-form"));
        var confirm = pages[0].GetByRole(AriaRole.Button, new() { Name = "Confirmar simples", Exact = true });
        var dialog = pages[0].GetByRole(AriaRole.Dialog, new() { Name = "Confirmar", Exact = true });
        var more = pages[1].GetByRole(AriaRole.Button, new() { Name = "Mais opções", Exact = true }).First;
        var panel = pages[1].GetByRole(AriaRole.Dialog, new() { Name = "Mais opções" });
        var provider = pages[2].GetByTestId("data-grid-form-provider");
        var add = provider.GetByRole(AriaRole.Button, new() { Name = "Adicionar", Exact = true });
        var editor = provider.GetByRole(AriaRole.Dialog, new() { Name = "Novo cliente" });
        var cancel = editor.GetByRole(AriaRole.Button, new() { Name = "Cancelar", Exact = true });
        await Expect(provider.GetByText("Alice Provider", new() { Exact = true })).ToBeVisibleAsync();

        for (var cycle = 0; cycle < cycles; cycle++)
        {
            await Task.WhenAll(confirm.PressAsync("Enter"), more.ClickAsync(), add.ClickAsync());
            await Task.WhenAll(Expect(dialog.Locator(":focus")).ToHaveCountAsync(1),
                Expect(panel).ToBeVisibleAsync(), Expect(editor).ToBeVisibleAsync());
            await panel.Locator("button").First.FocusAsync();
            await Task.WhenAll(pages[0].Keyboard.PressAsync("Escape"),
                pages[1].Keyboard.PressAsync("Escape"), cancel.ClickAsync());
            await Task.WhenAll(Expect(dialog).ToHaveCountAsync(0), Expect(panel).ToBeHiddenAsync(),
                Expect(editor).ToHaveCountAsync(0), Expect(confirm).ToBeFocusedAsync(), Expect(more).ToBeFocusedAsync());
            Assert.Empty(errors);
        }
    }
}
