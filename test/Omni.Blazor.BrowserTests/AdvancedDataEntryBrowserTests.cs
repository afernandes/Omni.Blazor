using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class AdvancedDataEntryBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Numeric_RepeatedNavigation_ReleasesHandlersOnDetachedInputs()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        for (var iteration = 0; iteration < 3; iteration++)
        {
            var input = page.Locator(".omni-numeric-input").First;
            await WaitForNumericInteractivityAsync(input);
            await using var previous = (await input.ElementHandleAsync())!;
            await page.EvaluateAsync("url => Blazor.navigateTo(url, false, false)", $"{fixture.BaseUrl}/showcase/textbox");
            await Assertions.Expect(page.Locator("#text-v1")).ToBeVisibleAsync();
            await using var detached = await page.WaitForFunctionAsync(
                "e => !e.isConnected && !e.dataset.omniNumericReady", previous);
            Assert.True(await previous.EvaluateAsync<bool>("""
                e => e.dispatchEvent(new KeyboardEvent('keydown', { key: 'x', cancelable: true }))
                """));
            await page.EvaluateAsync("url => Blazor.navigateTo(url, false, false)", $"{fixture.BaseUrl}/showcase/numeric");
        }
        await WaitForNumericInteractivityAsync(page.Locator(".omni-numeric-input").First);
    }

    [Fact]
    public async Task Numeric_Composition_DoesNotFilterOrFormatIntermediateText()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.GetByTestId("numeric-auto-2").Locator("input");
        await WaitForNumericInteractivityAsync(input);
        var accepted = await input.EvaluateAsync<bool>("""
            e => {
                const allowed = e.dispatchEvent(new KeyboardEvent('keydown', {
                    key: 'x', isComposing: true, bubbles: true, cancelable: true
                }));
                e.value = '１２';
                e.dispatchEvent(new InputEvent('input', { bubbles: true, isComposing: true }));
                return allowed && e.value === '１２';
            }
            """);
        Assert.True(accepted);
        await input.EvaluateAsync("""
            e => {
                e.value = '１２３';
                e.dispatchEvent(new InputEvent('input', { bubbles: true, isComposing: true }));
                e.dispatchEvent(new CompositionEvent('compositionend', { bubbles: true, data: '１２３' }));
            }
            """);
        await Assertions.Expect(input).ToHaveValueAsync("1,23");
    }

    [Fact]
    public async Task Numeric_filters_invalid_keys_without_relying_on_browser_globals()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);

        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        ILocator input = page.Locator(".omni-numeric-input").First;
        await WaitForNumericInteractivityAsync(input);
        await input.FocusAsync();
        await input.PressAsync("Control+A");
        await input.PressAsync("Backspace");
        await input.PressSequentiallyAsync("fgh1");

        Assert.Equal("1", await input.InputValueAsync());
        Assert.Empty(errors);
    }

    [Fact]
    public async Task Numeric_auto_decimal_separator_keeps_the_configured_fixed_scale()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);

        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");

        ILocator twoDecimals = page.GetByTestId("numeric-auto-2").Locator("input");
        await twoDecimals.WaitForAsync();
        await ClearAsync(twoDecimals);
        await twoDecimals.PressSequentiallyAsync("123");
        Assert.Equal("1,23", await twoDecimals.InputValueAsync());
        await twoDecimals.PressAsync("Backspace");
        Assert.Equal("0,12", await twoDecimals.InputValueAsync());
        await twoDecimals.BlurAsync();
        Assert.Equal("0,12", await twoDecimals.InputValueAsync());

        await ClearAsync(twoDecimals);
        await twoDecimals.PressSequentiallyAsync("١٢٣");
        Assert.Equal("1,23", await twoDecimals.InputValueAsync());

        ILocator threeDecimals = page.GetByTestId("numeric-auto-3").Locator("input");
        await ClearAsync(threeDecimals);
        await threeDecimals.PressSequentiallyAsync("1234");
        Assert.Equal("1,234", await threeDecimals.InputValueAsync());

        ILocator fourDecimals = page.GetByTestId("numeric-auto-4").Locator("input");
        await ClearAsync(fourDecimals);
        await fourDecimals.PressSequentiallyAsync("12345");
        Assert.Equal("1,2345", await fourDecimals.InputValueAsync());

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("numeric-amount2", "0,12", "123", "1,23")]
    [InlineData("numeric-amount2", "0,12", "١٢٣", "1,23")]
    [InlineData("numeric-dv", "12", "34", "34")]
    public async Task Numeric_RefocusBeforeChangeResponse_PreservesNewDigitsAndCaret(
        string inputId, string committed, string digits, string expected)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var amount = page.Locator($"#{inputId}");
        var counter = page.Locator("#numeric-iv");
        await WaitForNumericInteractivityAsync(amount);
        await WaitForNumericInteractivityAsync(counter);
        var previous = await counter.InputValueAsync();

        // Keep both edits in one browser turn so the server cannot reply between them.
        await amount.EvaluateAsync("""
            (el, [committed, digits]) => {
                el.focus();
                el.value = committed;
                el.dispatchEvent(new Event("change", { bubbles: true }));
                el.blur();
                el.focus();
                el.value = digits;
                el.dispatchEvent(new Event("input", { bubbles: true }));
                el.setSelectionRange(1, 1);
                document.getElementById("numeric-iv").dispatchEvent(
                    new KeyboardEvent("keydown", { key: "ArrowUp", bubbles: true }));
            }
            """, new[] { committed, digits });

        // Wait for a subsequent round trip on the same circuit, without moving focus.
        await Assertions.Expect(counter).Not.ToHaveValueAsync(previous);
        await Assertions.Expect(amount).ToBeFocusedAsync();
        Assert.Equal(expected, await amount.InputValueAsync());
        Assert.Equal(1, await amount.EvaluateAsync<int>("el => el.selectionStart"));
    }

    [Fact]
    public async Task Numeric_UnchangedEdit_FormatsClampsAndRestoresRejectedText()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var integer = page.Locator("#numeric-iv");
        await WaitForNumericInteractivityAsync(integer);
        await integer.FillAsync("1200");
        await integer.PressAsync("Enter");
        await Assertions.Expect(integer).ToHaveValueAsync("999");

        await integer.FillAsync("");
        await integer.BlurAsync();
        await Assertions.Expect(integer).ToHaveValueAsync("999");

        var amount = page.Locator("#numeric-dv");
        await WaitForNumericInteractivityAsync(amount);
        await amount.FillAsync("12");
        await amount.BlurAsync();
        await Assertions.Expect(amount).ToHaveValueAsync("12,00");
    }

    private static async Task ClearAsync(ILocator input)
    {
        await WaitForNumericInteractivityAsync(input);
        await input.FocusAsync();
        await input.PressAsync("Control+A");
        await input.PressAsync("Backspace");
    }

    // The page can render before the isolated module has attached its handlers to this input.
    private static Task WaitForNumericInteractivityAsync(ILocator input) =>
        Assertions.Expect(input).ToHaveAttributeAsync("data-omni-numeric-ready", "true");

    [Fact]
    public async Task Typed_data_filter_serializes_and_updates_the_effective_query()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/datafilter");
        await page.GetByTestId("data-filter-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator filter = page.GetByTestId("typed-data-filter");
        await filter.WaitForAsync();

        Assert.Equal(3, await filter.Locator(".omni-datafilter-condition").CountAsync());
        string sectionText = await filter
            .Locator("xpath=ancestor::section[contains(@class,'omni-section')][1]")
            .TextContentAsync() ?? string.Empty;
        Assert.Contains("\"version\":1", sectionText, StringComparison.Ordinal);
        Assert.Contains("\"field\":\"active\"", sectionText, StringComparison.Ordinal);

        ILocator ageCondition = filter.Locator(".omni-datafilter-condition").Nth(2);
        ILocator ageInput = ageCondition.Locator(".omni-numeric-input");
        await ageInput.FillAsync("50");
        await ageInput.BlurAsync();
        await page.WaitForTimeoutAsync(250);
        string resultText = await page.GetByTestId("typed-data-filter-result").InnerTextAsync();
        Assert.Equal("Resultado tipado: 2 de 8", string.Join(' ', resultText.Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries)));

        AssertNoAxeViolations(await filter.RunAxe());
        Assert.Empty(errors);
    }

    [Fact]
    public async Task EntityPicker_selects_a_local_entity_and_dialog_is_accessible()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/entity-picker");
        await page.GetByTestId("entity-picker-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator scope = page.GetByTestId("entity-picker-local");

        // The trigger is a combobox, so the <label for> names it and the selected entity
        // is its value. Asserting both is the point: when this was a plain button the
        // label won the accessible name outright and the selection stopped being
        // announced at all, which no screenshot would have shown.
        // Exact, because role-name matching is a substring match and the grid's own search
        // box is a combobox too — "Fornecedor" would also match "Buscar fornecedor".
        ILocator trigger = scope.GetByRole(AriaRole.Combobox, new() { Name = "Fornecedor", Exact = true });
        await Assertions.Expect(trigger).ToHaveTextAsync("Café Aurora — Campinas");
        await trigger.ClickAsync();
        ILocator dialog = scope.GetByRole(AriaRole.Dialog, new() { Name = "Selecionar fornecedor" });
        await dialog.WaitForAsync();
        AssertNoAxeViolations(await dialog.RunAxe());
        await dialog.Locator("tbody tr")
            .Filter(new LocatorFilterOptions { HasTextString = "Padaria Central" })
            .ClickAsync();

        await Assertions.Expect(trigger).ToHaveTextAsync("Padaria Central — São Paulo");
        Assert.Contains("41000000-0000-0000-0000-000000000002", await scope.TextContentAsync());
        Assert.Empty(errors);
    }

    [Fact]
    public async Task DataFormWizard_validates_and_reacts_to_conditional_steps()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-form-wizard");
        await page.GetByTestId("data-form-wizard-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator wizard = page.GetByTestId("data-form-wizard");

        await wizard.GetByRole(AriaRole.Button, new() { Name = "Próximo", Exact = true }).ClickAsync();
        await wizard.Locator(".omni-data-form-validation-summary").WaitForAsync();
        await wizard.Locator("input[name='Nome']").FillAsync("Ana Browser");
        await wizard.Locator("input[name='Email']").FillAsync("ana@exemplo.com");
        await wizard.GetByRole(AriaRole.Button, new() { Name = "Próximo", Exact = true }).ClickAsync();
        await wizard.GetByRole(AriaRole.Heading, new() { Name = "Perfil", Exact = true }).WaitForAsync();
        await wizard.Locator("input[name='PessoaJuridica']").CheckAsync();
        await wizard.GetByRole(AriaRole.Button, new() { Name = "Próximo", Exact = true }).ClickAsync();
        await wizard.GetByRole(AriaRole.Heading, new() { Name = "Empresa", Exact = true }).WaitForAsync();

        AssertNoAxeViolations(await wizard.RunAxe());
        Assert.Empty(errors);
    }

    [Fact]
    public async Task DataImport_previews_validation_and_imports_only_valid_rows()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-import");
        await page.GetByTestId("data-import-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator scope = page.GetByTestId("data-import");

        await scope.GetByRole(AriaRole.Button, new() { Name = "Carregar arquivo de exemplo", Exact = true }).ClickAsync();
        await scope.GetByText("Pré-visualização validada", new() { Exact = true }).WaitForAsync();
        await scope.GetByText(
            "1 linha válida, 1 linha inválida, 2 linhas no total",
            new() { Exact = true }).WaitForAsync();
        AssertNoAxeViolations(await scope.RunAxe());
        await scope.GetByRole(AriaRole.Button, new() { Name = "Importar dados", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Status)
            .GetByText("1 produto(s) importado(s); 1 linha(s) rejeitada(s).", new() { Exact = true })
            .WaitForAsync();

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
                    string.Join(Environment.NewLine, violation.Nodes.Select(node => node.Html)))));
    }
}
