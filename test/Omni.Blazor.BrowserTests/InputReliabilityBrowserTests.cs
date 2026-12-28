using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class InputReliabilityBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task NumpadDecimal_ReplacesSelectedSeparator_PublishesExactlyOnceAndRespectsCancellation()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("#numeric-dv");
        await Expect(input).ToHaveAttributeAsync("data-omni-numeric-ready", "true");
        var result = await input.EvaluateAsync<string[]>("""
            el => {
                const press = () => el.dispatchEvent(new KeyboardEvent('keydown',
                    { key: '.', code: 'NumpadDecimal', bubbles: true, cancelable: true }));
                let count = 0;
                el.addEventListener('input', () => count++);
                el.value = '12,34';
                el.setSelectionRange(1, 4);
                press();
                const replaced = el.value;
                const caret = el.selectionStart;
                press();
                el.value = '56';
                el.readOnly = true;
                press();
                el.readOnly = false;
                el.addEventListener('beforeinput', e => e.preventDefault(), { once: true });
                press();
                return [replaced, String(caret), el.value, String(count)];
            }
            """);
        Assert.Equal(["1,4", "2", "56", "1"], result);
    }

    [Theory]
    [InlineData(1280, 900)]
    [InlineData(390, 480)]
    public async Task Submit_InvalidThenCorrected_FocusesEditorAndClearsErrorWithoutLosingLabel(int width, int height)
    {
        await using var context = await fixture.CreateContextAsync(width: width, height: height);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-form");
        await page.GetByTestId("data-form-interactive").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        var form = page.Locator(".omni-data-form").First;
        var name = form.Locator("input[name=Nome]");
        var save = form.GetByRole(AriaRole.Button, new() { Name = "Salvar cliente" });
        await name.FillAsync("");
        await save.PressAsync("Enter");
        await Expect(name).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(name).ToBeFocusedAsync();
        await Expect(name).ToBeInViewportAsync();
        await Expect(name).ToHaveAccessibleNameAsync(new System.Text.RegularExpressions.Regex("Nome", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        await name.FillAsync("Ana");
        await save.PressAsync("Enter");
        await Expect(name).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(name).ToHaveValueAsync("Ana");
        var result = await form.RunAxe();
        Assert.Empty(result.Violations.Select(rule => rule.Id));
    }

    [Fact]
    public async Task Paste_ForeignSeparators_RejectsMalformedGroupsAndRestoresInvalidCommit()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("#numeric-dv");
        await Expect(input).ToHaveAttributeAsync("data-omni-numeric-ready", "true");
        await input.FillAsync("42");
        await input.BlurAsync();
        await Expect(input).ToHaveValueAsync("42,00");
        var allowed = await input.EvaluateAsync<bool[]>("""
            el => ['12.34', '1,234.56', '12 34', '12,34'].map(text => {
                el.select();
                const event = new Event('paste', { bubbles: true, cancelable: true });
                Object.defineProperty(event, 'clipboardData', { value: { getData: () => text } });
                return el.dispatchEvent(event);
            })
            """);
        Assert.Equal([false, false, false, true], allowed);
        await input.FillAsync("12.34");
        await input.BlurAsync();
        await Expect(input).ToHaveValueAsync("42,00");
    }

    [Fact]
    public async Task FixedScale_PasteAndNegativeEdit_PreservesSignScaleAndSelection()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("#numeric-amount2");
        await Expect(input).ToHaveAttributeAsync("data-omni-numeric-ready", "true");
        var accepted = await input.EvaluateAsync<bool[]>("""
            el => ['-1234', '-12,34', '1.234,56', '12,3', '12.34', 'abc123', '1-2', '0,005'].map(text => {
                el.select();
                const event = new Event('paste', { bubbles: true, cancelable: true });
                Object.defineProperty(event, 'clipboardData', { value: { getData: () => text } });
                return el.dispatchEvent(event);
            })
            """);
        Assert.Equal([true, true, true, false, false, false, false, false], accepted);
        await input.PressAsync("Control+a");
        await input.PressSequentiallyAsync("-1234");
        await Expect(input).ToHaveValueAsync("-12,34");
        await input.EvaluateAsync("el => el.setSelectionRange(2, 3)");
        await input.PressAsync("9");
        await Expect(input).ToHaveValueAsync("-19,34");
        await input.EvaluateAsync("el => el.setSelectionRange(4, 4)");
        await input.PressAsync("Backspace");
        await Expect(input).ToHaveValueAsync("-1,34");
        await input.EvaluateAsync("el => el.setSelectionRange(2, 2)");
        await input.PressAsync("Delete");
        await Expect(input).ToHaveValueAsync("-0,14");
        await input.BlurAsync();
        await Expect(input).ToHaveValueAsync("-0,14");
    }
}
