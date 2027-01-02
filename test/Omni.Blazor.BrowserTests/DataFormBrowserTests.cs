using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class DataFormBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("light", "#1847b9", "#ffffff", "#f0fdfa", "#134e4a")]
    [InlineData("dark", "#5eead4", "#042f2e", "#0f172a", "#f1f5f9")]
    public async Task DataForm_ExportedThemeAndInvalidSubmission_KeepsContrastAndKeyboardFocus(
        string mode, string accent, string foreground, string surface, string text)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/theme-picker");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var studio = page.GetByTestId("theme-studio");
        await studio.GetByText("Código e importação").ClickAsync();
        var json = System.Text.Json.JsonSerializer.Serialize(new { accent, foreground, surface, text, radius = 12, gap = 16 });
        await studio.GetByLabel("Importar JSON").FillAsync(json);
        await studio.GetByText("Aplicar JSON").ClickAsync();
        var export = studio.GetByLabel("CSS do tema");
        await Assertions.Expect(export).ToHaveValueAsync(new System.Text.RegularExpressions.Regex(
            surface, System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        var css = await export.InputValueAsync();

        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-form");
        await page.GetByTestId("data-form-interactive").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await page.EvaluateAsync("mode => document.documentElement.dataset.theme = mode", mode);
        await page.AddStyleTagAsync(new() { Content = css + "\n* { transition: none !important; }" });
        var form = page.Locator(".omni-data-form").First;
        var input = form.Locator("input[name=Nome]");
        await form.EvaluateAsync("form => form.parentElement.classList.add('brand')");
        var actual = await input.EvaluateAsync<string>("e => getComputedStyle(e).getPropertyValue('--omni-bg').trim()");
        Assert.Equal(surface, actual, ignoreCase: true);
        await form.GetByRole(AriaRole.Button, new() { Name = "Salvar cliente" }).PressAsync("Enter");
        await Assertions.Expect(input).ToHaveAttributeAsync("aria-invalid", "true");
        var link = form.Locator(".omni-data-form-validation-link").First;
        await link.PressAsync("Enter");
        await Assertions.Expect(input).ToBeFocusedAsync();
        var result = await form.RunAxe();
        Assert.True(!result.Violations.Any(), string.Join(Environment.NewLine, result.Violations.SelectMany(
            violation => violation.Nodes.Select(node => $"{violation.Id} {node.Target.Selector} {string.Join(" ", node.Any.Select(check => check.Message))}"))));
    }

    [Fact]
    public async Task Submit_RapidClicksAndNativeSubmit_ConfirmsOnlyOnce()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/form-validation");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var username = page.Locator("#formvalidation-asyncmodel-username");
        var form = page.Locator("form:has(#formvalidation-asyncmodel-username)");
        var save = form.GetByRole(AriaRole.Button, new() { Name = "Salvar", Exact = true });
        await username.FillAsync("teste_rapido");
        await Assertions.Expect(save).ToBeEnabledAsync();
        // Issue the activations before a Server render can disable the button.
        await save.EvaluateAsync("""
            button => {
                button.click();
                button.click();
                button.form.requestSubmit();
            }
            """);
        await username.PressAsync("Enter");
        await Assertions.Expect(page.GetByText("Conta criada", new() { Exact = true })).ToHaveCountAsync(1);
        await Assertions.Expect(save).ToBeEnabledAsync();
    }

    [Fact]
    public async Task Labels_and_validation_summary_focus_the_real_editor()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-form");
        await page.GetByTestId("data-form-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator form = page.Locator(".omni-data-form").First;
        await form.Locator("input[name='Nome']").WaitForAsync();

        ILocator label = form.Locator("label.omni-field-label").Filter(new LocatorFilterOptions
        {
            HasTextString = "Nome"
        }).First;
        string? targetId = await label.GetAttributeAsync("for");
        Assert.False(string.IsNullOrWhiteSpace(targetId));
        await label.ClickAsync();
        Assert.Equal(targetId, await page.EvaluateAsync<string>("document.activeElement?.id"));

        await form.GetByRole(AriaRole.Button, new() { Name = "Salvar cliente" }).ClickAsync();
        ILocator summaryLink = form.Locator(".omni-data-form-validation-link").First;
        await summaryLink.WaitForAsync();
        await Assertions.Expect(form.Locator("input[name='Nome']")).ToHaveAttributeAsync("aria-invalid", "true");
        var summary = form.Locator(".omni-data-form-validation-summary[role=alert]");
        await Assertions.Expect(summary).ToHaveAttributeAsync("aria-atomic", "true");
        await summaryLink.FocusAsync();
        await summaryLink.PressAsync("Enter");
        await Assertions.Expect(form.Locator("input[name='Nome']")).ToBeFocusedAsync();
        await summaryLink.ClickAsync();
        await page.WaitForFunctionAsync(
            "expected => document.activeElement?.id === expected",
            targetId);
        Assert.Equal(targetId, await page.EvaluateAsync<string>("document.activeElement?.id"));
    }

    [Fact]
    public async Task Container_layout_and_keyboard_lookup_follow_the_local_width_and_dependencies()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-form");
        await page.GetByTestId("data-form-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator scope = page.GetByTestId("data-form-browser");
        await scope.WaitForAsync();

        string columns = await scope.Locator(".omni-data-form-grid").First
            .EvaluateAsync<string>("element => getComputedStyle(element).gridTemplateColumns");
        Assert.Single(columns.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        ILocator country = scope.Locator(".omni-select-trigger").Nth(0);
        await country.ClickAsync();
        await scope.GetByRole(AriaRole.Option, new() { Name = "Argentina" }).WaitForAsync();
        await country.FocusAsync();
        await country.PressAsync("ArrowDown");
        await scope.Locator(".omni-select-option.omni-active")
            .Filter(new LocatorFilterOptions { HasTextString = "Argentina" })
            .WaitForAsync();
        await country.PressAsync("Enter");
        await scope.GetByRole(AriaRole.Option, new() { Name = "Argentina" })
            .WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden });

        ILocator state = scope.Locator(".omni-select-trigger").Nth(1);
        await state.ClickAsync();
        await scope.GetByRole(AriaRole.Option, new() { Name = "Buenos Aires" }).WaitForAsync();
    }

    [Fact]
    public async Task DataForm_advanced_scope_has_no_axe_violations()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-form");
        await page.GetByTestId("data-form-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator scope = page.GetByTestId("data-form-browser");
        await scope.WaitForAsync();

        AxeResult result = await scope.RunAxe();

        Assert.True(
            result.Violations is null || !result.Violations.Any(),
            result.Violations is null
                ? string.Empty
                : string.Join(Environment.NewLine, result.Violations.Select(violation =>
                    $"{violation.Id}: {violation.HelpUrl}")));
    }

    [Fact]
    public async Task Rapid_model_replacement_and_navigation_do_not_surface_unobserved_browser_errors()
    {
        await using IBrowserContext context = await fixture.CreateContextAsync();
        IPage page = await context.NewPageAsync();
        List<string> errors = [];
        page.PageError += (_, error) => errors.Add(error);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-form");
        await page.GetByTestId("data-form-interactive").WaitForAsync(
            new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        ILocator scope = page.GetByTestId("data-form-browser");
        await scope.WaitForAsync();

        await scope.Locator(".omni-select-trigger").Nth(1).ClickAsync();
        await scope.GetByTestId("replace-data-form-model").ClickAsync();
        await scope.GetByTestId("replace-data-form-model").ClickAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/button");
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        Assert.Empty(errors);
    }
}
