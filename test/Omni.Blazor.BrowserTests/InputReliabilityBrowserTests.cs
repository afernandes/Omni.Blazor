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

    [Theory]
    [InlineData("numeric", "#numeric-amount2")]
    [InlineData("masked", "[placeholder='000.000.000-00'][data-omni-mask-ready]")]
    public async Task History_FormattedEditor_UndoesRedoesAndHonorsCancellation(string route, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator(selector).First;
        await Expect(input).ToHaveAttributeAsync(route == "numeric" ? "data-omni-numeric-ready" : "data-omni-mask-ready", "true");
        await input.PressAsync("Control+a");
        await input.PressSequentiallyAsync("123");
        var before = await input.InputValueAsync();
        await input.PressAsync("4");
        var after = await input.InputValueAsync();
        Assert.NotEqual(before, after);
        await input.EvaluateAsync("el => el.addEventListener('beforeinput', e => e.preventDefault(), { once: true })");
        await input.PressAsync("Control+z");
        Assert.Equal(after, await input.InputValueAsync());
        await input.PressAsync("Control+z");
        Assert.Equal(before, await input.InputValueAsync());
        await input.PressAsync("Control+y");
        Assert.Equal(after, await input.InputValueAsync());
        await input.PressAsync("Control+z");
        await input.PressAsync("5");
        var alternate = await input.InputValueAsync();
        Assert.NotEqual(after, alternate);
        await input.PressAsync("Control+Shift+z");
        Assert.Equal(alternate, await input.InputValueAsync());
    }

    [Fact]
    public async Task MaskedPaste_CancelledBeforeInput_PreservesSelectionAndValue()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/masked");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("[placeholder='000.000.000-00'][data-omni-mask-ready]").First;
        var result = await input.EvaluateAsync<string>("""
            el => {
                el.value = '123.456.789-01';
                el.setSelectionRange(4, 7);
                el.addEventListener('beforeinput', e => e.preventDefault(), { once: true });
                const event = new Event('paste', { bubbles: true, cancelable: true });
                Object.defineProperty(event, 'clipboardData', { value: { getData: () => ' 987 ' } });
                el.dispatchEvent(event);
                return [el.value, el.selectionStart, el.selectionEnd].join('/');
            }
            """);
        Assert.Equal("123.456.789-01/4/7", result);
    }

    [Theory]
    [InlineData(640)]
    [InlineData(320)]
    public async Task Numeric_NarrowViewport_KeepsLabelFocusAndEditorVisible(int width)
    {
        await using var context = await fixture.CreateContextAsync(width: width, height: 720);
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.GetByLabel("2 casas", new() { Exact = true });
        await Expect(input).ToHaveAttributeAsync("data-omni-numeric-ready", "true");
        await input.FocusAsync();
        await Expect(input).ToBeFocusedAsync();
        await Expect(input).ToBeInViewportAsync(new() { Ratio = 0.99f });
        await Expect(input).ToHaveAccessibleNameAsync("2 casas");
        var result = await page.GetByTestId("numeric-auto-2").RunAxe();
        Assert.Empty(result.Violations.Select(rule => rule.Id));
    }

    [Fact]
    public async Task Detach_RepeatedFormattedEditors_ReleaseInputAndHistoryHandlers()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var leaks = await page.EvaluateAsync<int>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-inputs.js', document.baseURI));
                let retained = 0;
                for (let i = 0; i < 100; i++) {
                    const el = document.createElement('input');
                    el.dataset.omniMask = '99-99';
                    document.body.append(el);
                    const mask = i % 2 === 0;
                    const handle = mask ? invoke('mountMask', [el])
                        : invoke('numericAttach', [el, false, ',', null, null, true, 2]);
                    el.dispatchEvent(new InputEvent('beforeinput', { inputType: 'insertText', cancelable: true }));
                    el.value = '1234';
                    el.dispatchEvent(new Event('input'));
                    if (mask) handle.dispose();
                    else invoke('numericDetach', [el]);
                    if (!el.dispatchEvent(new KeyboardEvent('keydown', { key: 'z', ctrlKey: true, cancelable: true })))
                        retained++;
                    el.value = '4321';
                    el.dispatchEvent(new Event('input'));
                    if (el.value !== '4321') retained++;
                    el.remove();
                }
                return retained;
            }
            """);
        Assert.Equal(0, leaks);
    }

    [Theory]
    [InlineData("insertFromDrop")]
    [InlineData("insertReplacementText")]
    public async Task FixedScale_ExternalReplacement_RejectsForeignDecimalWithoutRescaling(string type)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("#numeric-amount2");
        await Expect(input).ToHaveAttributeAsync("data-omni-numeric-ready", "true");
        var result = await input.EvaluateAsync<string>("""
            (el, inputType) => {
                el.select();
                const accepts = data => el.dispatchEvent(new InputEvent('beforeinput',
                    { inputType, data, bubbles: true, cancelable: true }));
                const valid = accepts('12,34');
                const invalid = accepts('12.34');
                el.value = '12.34';
                el.dispatchEvent(new InputEvent('input', { inputType, bubbles: true }));
                return [valid, invalid, el.value].join('/');
            }
            """, type);
        Assert.Equal("true/false/12.34", result);
        await input.PressAsync("Enter");
        await Expect(input).Not.ToHaveValueAsync("12.34");
        await Expect(input).Not.ToHaveValueAsync("1.234,00");
    }
}
