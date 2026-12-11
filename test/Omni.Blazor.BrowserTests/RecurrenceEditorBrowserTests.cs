using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class RecurrenceEditorBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task RecurrenceEditor_ImportacaoCron_ConfereAntesDeAplicar()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(fixture.BaseUrl + "/showcase/recurrence-editor");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var editor = page.Locator(".omni-recurrence-editor").First;
        var preview = editor.Locator("section");
        await editor.Locator("summary").ClickAsync();
        var output = editor.GetByLabel("Expressão gerada");
        await Assertions.Expect(output).ToHaveValueAsync("0 9 * * WED");
        var expression = editor.GetByLabel("Expressão para importar");
        await expression.FillAsync("*/15 * * * *");
        await editor.GetByRole(AriaRole.Button, new() { Name = "Conferir importação" }).ClickAsync();
        await Assertions.Expect(editor.GetByRole(AriaRole.Alert)).ToBeVisibleAsync();
        await Assertions.Expect(output).ToHaveValueAsync("0 9 * * WED");
        await expression.FillAsync("30 8 * * MON,FRI");
        await editor.GetByRole(AriaRole.Button, new() { Name = "Conferir importação" }).ClickAsync();
        await Assertions.Expect(editor.Locator("details ol li")).ToHaveCountAsync(6);
        await Assertions.Expect(output).ToHaveValueAsync("0 9 * * WED");
        await editor.GetByRole(AriaRole.Button, new() { Name = "Aplicar", Exact = true }).ClickAsync();
        await Assertions.Expect(output).ToHaveValueAsync("30 8 * * MON,FRI");
        await Assertions.Expect(preview).ToContainTextAsync("sexta-feira");
        await editor.GetByRole(AriaRole.Combobox, new() { Name = "Dialeto" }).ClickAsync();
        await editor.GetByRole(AriaRole.Option, new() { Name = "Quartz" }).ClickAsync();
        await Assertions.Expect(output).ToHaveValueAsync("0 30 8 ? * MON,FRI");
        await editor.GetByLabel("Fuso horário").FillAsync("Fuso/Invalido");
        await editor.GetByLabel("Fuso horário").PressAsync("Tab");
        await Assertions.Expect(editor.GetByRole(AriaRole.Alert)).ToContainTextAsync("fuso válido");
        await Assertions.Expect(preview.Locator("time")).ToHaveCountAsync(0);
        await editor.GetByLabel("Fuso horário").FillAsync("UTC");
        await editor.GetByLabel("Fuso horário").PressAsync("Tab");
        await Assertions.Expect(preview.Locator("time")).ToHaveCountAsync(6);
    }

    [Theory]
    [InlineData(1366, "light")]
    [InlineData(390, "dark")]
    public async Task Showcase_EdicaoSemanalEMensal_PreservaDiasELimites(int width, string theme)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, 900);
        await page.GotoAsync(fixture.BaseUrl + "/showcase/recurrence-editor");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
        var editors = page.Locator(".omni-recurrence-editor");
        var weekly = editors.First;
        var frequency = weekly.GetByRole(AriaRole.Combobox, new() { Name = "Frequência" });
        await frequency.ClickAsync();
        await weekly.GetByRole(AriaRole.Option, new() { Name = "Mensal" }).ClickAsync();
        await Assertions.Expect(frequency).ToHaveTextAsync("Mensal");
        await frequency.ClickAsync();
        await weekly.GetByRole(AriaRole.Option, new() { Name = "Semanal" }).ClickAsync();
        var selected = weekly.Locator(".omni-recurrence-options .omni-check-input:checked");
        Assert.Equal("none", await selected.EvaluateAsync<string>("el => getComputedStyle(el).appearance"));
        await selected.ClickAsync();
        await Assertions.Expect(weekly.GetByRole(AriaRole.Status)).ToBeVisibleAsync();
        await Assertions.Expect(selected).ToHaveCountAsync(1);
        var monthly = editors.Nth(1);
        await Assertions.Expect(monthly.Locator("time")).ToHaveCountAsync(2);
        await monthly.GetByRole(AriaRole.Button, new() { NameRegex = new("^Remover") }).ClickAsync();
        await Assertions.Expect(monthly.Locator("time")).ToHaveCountAsync(3);
        await Assertions.Expect(monthly.Locator("time").Nth(1)).ToHaveAttributeAsync("datetime", new System.Text.RegularExpressions.Regex("^2027-03-31"));
        Assert.True(await weekly.EvaluateAsync<bool>("element => element.scrollWidth <= element.clientWidth"));
        var audit = await weekly.RunAxe();
        Assert.Empty(audit.Violations);
    }
}
