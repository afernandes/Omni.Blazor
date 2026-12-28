using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class MaskedInputBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Paste_PartialReplacement_ValidatesResultAndPreservesSuffix()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var input = page.GetByPlaceholder("000.000.000-00", new() { Exact = true }).First;
        await Expect(input).ToHaveAttributeAsync("data-omni-mask-ready", "true");
        var results = await input.EvaluateAsync<string[]>("""
            async mask => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-inputs.js', document.baseURI));
                function paste(el, text) {
                    const event = new Event('paste', { bubbles: true, cancelable: true });
                    Object.defineProperty(event, 'clipboardData', { value: { getData: () => text } });
                    return el.dispatchEvent(event);
                }
                mask.value = '123.456.789-01';
                mask.setSelectionRange(4, 7);
                paste(mask, ' 987 ');
                const numeric = document.createElement('input');
                document.body.append(numeric);
                invoke('numericAttach', [numeric, false, ',', 10, 50, false, 2]);
                try {
                    numeric.value = '12,34';
                    numeric.setSelectionRange(1, 2);
                    const accepted = paste(numeric, '9');
                    numeric.setSelectionRange(0, 1);
                    const rejected = !paste(numeric, '20');
                    return [mask.value, String(accepted), String(rejected)];
                } finally {
                    invoke('numericDetach', [numeric]);
                    numeric.remove();
                }
            }
            """);
        Assert.Equal(["123.987.789-01", "true", "true"], results);
    }

    [Fact]
    public async Task Numeric_MiddleEdit_KeepsCaretBeforeUnchangedDigits()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.GetByTestId("numeric-auto-2").Locator("input");
        await Expect(input).ToHaveAttributeAsync("data-omni-numeric-ready", "true");
        var result = await input.EvaluateAsync<string>("""
            e => {
                e.focus();
                e.value = '1234,56';
                e.setSelectionRange(2, 2);
                e.dispatchEvent(new Event('input', { bubbles: true }));
                return e.value + '/' + e.selectionStart;
            }
            """);
        Assert.Equal("1234,56/2", result);
    }

    [Fact]
    public async Task Input_TwoEditsInOneTurn_FormatsBeforeNextEditAndKeepsCaret()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var input = page.GetByPlaceholder("000.000.000-00", new() { Exact = true }).First;
        await Expect(input).ToHaveAttributeAsync("data-omni-mask-ready", "true");
        await input.FocusAsync();
        var first = await input.EvaluateAsync<string>("""
            e => {
                e.value = '123456';
                e.dispatchEvent(new Event('input', { bubbles: true }));
                const first = e.value;
                e.value = '1x23.456';
                e.setSelectionRange(2, 2);
                e.dispatchEvent(new Event('input', { bubbles: true }));
                return first;
            }
            """);
        await Expect(page.GetByText("CPF (raw) = 123456")).ToBeVisibleAsync();
        await Expect(input).ToHaveValueAsync("123.456");
        Assert.Equal(1, await input.EvaluateAsync<int>("e => e.selectionStart"));
        Assert.Equal("123.456", first);
    }

    [Fact]
    public async Task Paste_DecoratedNumber_PreservesAllDigitsAndKeepMask()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var input = page.GetByPlaceholder("00.000.000/0000-00", new() { Exact = true }).Last;
        await Expect(input).ToHaveAttributeAsync("data-omni-mask-ready", "true");
        await input.FocusAsync();
        var handled = await input.EvaluateAsync<bool>("""
            e => {
                const data = new DataTransfer();
                data.setData('text/plain', ' 12.345.678 / 0001-90 ');
                // Firefox drops the DataTransfer passed to synthetic ClipboardEvent.
                const paste = new Event('paste', { bubbles: true, cancelable: true });
                Object.defineProperty(paste, 'clipboardData', { value: data });
                return !e.dispatchEvent(paste);
            }
            """);
        Assert.True(handled);
        await Expect(input).ToHaveValueAsync("12.345.678/0001-90");
        await Expect(page.GetByText("value = 12.345.678/0001-90")).ToBeVisibleAsync();
    }

    private async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/masked",
            new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }

    [Theory]
    [InlineData("Backspace", 4, "124.567.890-1", 2)]
    [InlineData("Delete", 3, "123.567.890-1", 3)]
    public async Task Delete_AdjacentToLiteral_RemovesOneEditableCharacter(string key, int position, string expected, int caret)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var input = page.GetByPlaceholder("000.000.000-00", new() { Exact = true }).First;
        await Expect(input).ToHaveAttributeAsync("data-omni-mask-ready", "true");
        await input.FillAsync("12345678901");
        await Expect(input).ToHaveValueAsync("123.456.789-01");
        await input.EvaluateAsync("(el, pos) => el.setSelectionRange(pos, pos)", position);
        await page.Keyboard.PressAsync(key);
        await Expect(input).ToHaveValueAsync(expected);
        Assert.Equal(caret, await input.EvaluateAsync<int>("el => el.selectionStart"));
    }

    [Fact]
    public async Task Paste_AccentedLettersAndUnicodeDigits_PreservesValidSlots()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var input = page.GetByPlaceholder("ABC-1234", new() { Exact = true }).First;
        await Expect(input).ToHaveAttributeAsync("data-omni-mask-ready", "true");
        await input.EvaluateAsync("""
            el => {
                const paste = new Event('paste', { bubbles: true, cancelable: true });
                Object.defineProperty(paste, 'clipboardData', { value: { getData: () => ' ÇÁB-１２３４ ' } });
                el.dispatchEvent(paste);
            }
            """);
        await Expect(input).ToHaveValueAsync("ÇÁB-１２３４");
    }
}
