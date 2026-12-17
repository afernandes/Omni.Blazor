using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class InputTimingBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task CompositionEnd_OptionalFinalInput_PublishesOnceAndCancelsOnDispose()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/masked");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var commits = await page.EvaluateAsync<string[]>("""
            async () => {
                const { invoke } = await import(new URL('_content/Omni.Blazor/js/modules/omni-inputs.js', document.baseURI));
                const host = document.createElement('div');
                const input = document.createElement('input');
                input.dataset.omniMask = '999.999';
                host.append(input);
                document.body.append(host);
                const seen = [];
                host.addEventListener('input', () => seen.push(input.value));
                const handle = invoke('mountMask', [input]);
                async function compose(value, native, dispose) {
                    input.dispatchEvent(new CompositionEvent('compositionstart', { bubbles: true }));
                    input.value = value;
                    input.dispatchEvent(new InputEvent('input', { bubbles: true, isComposing: true }));
                    input.dispatchEvent(new CompositionEvent('compositionend', { bubbles: true, data: value }));
                    if (native) input.dispatchEvent(new InputEvent('input', { bubbles: true }));
                    if (dispose) handle.dispose();
                    await new Promise(resolve => setTimeout(resolve, 0));
                }
                try {
                    await compose('123456', false, false);
                    await compose('654321', true, false);
                    await compose('111222', false, true);
                    return seen;
                } finally {
                    handle.dispose();
                    host.remove();
                }
            }
            """);
        Assert.Equal(["123.456", "654.321"], commits);
    }

    [Fact]
    public async Task TagInput_ComposingEnter_WaitsForCommittedText()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/taginput");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator(".omni-taginput-entry").First;
        await input.FillAsync("東京");
        Assert.True(await input.EvaluateAsync<bool>("""
            e => e.dispatchEvent(new KeyboardEvent('keydown', {
                key: 'Enter', isComposing: true, bubbles: true, cancelable: true
            }))
            """));
        await input.PressAsync("Enter");
        await Expect(page.Locator(".omni-taginput-chip-label").Filter(new() { HasText = "東京" })).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task Masked_ComposingInput_PreservesIntermediateTextUntilCommit()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/masked");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.GetByPlaceholder("000.000.000-00", new() { Exact = true }).First;
        await Expect(input).ToHaveAttributeAsync("data-omni-mask-ready", "true");
        await input.FocusAsync();
        await input.EvaluateAsync("""
            e => {
                e.value = '12x';
                e.dispatchEvent(new InputEvent('input', { bubbles: true, isComposing: true }));
            }
            """);
        await page.Locator(".omni-section-code-toggle").First.DispatchEventAsync("click");
        await Expect(page.Locator(".omni-section .omni-code-block").First).ToBeAttachedAsync();
        await Expect(input).ToHaveValueAsync("12x");
        await input.FillAsync("123456");
        await Expect(input).ToHaveValueAsync("123.456");
    }

    [Fact]
    public async Task Numeric_ImmediateBinding_KeepsDraftUntilCommit()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/numeric");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("#timing-Numeric");
        var value = page.GetByTestId("timing-Numeric-value");
        await input.FillAsync("012");
        await Expect(value).ToHaveTextAsync("Valor confirmado: 12");
        await Expect(input).ToHaveValueAsync("012");
        await input.FillAsync("123");
        await input.BlurAsync();
        await Expect(value).ToHaveTextAsync("Valor confirmado: 99");
        await Expect(input).ToHaveValueAsync("99");
        await input.FillAsync("");
        await Expect(value).ToHaveTextAsync("Valor confirmado:");
    }

    [Fact]
    public async Task TextBox_DeferredBinding_CommitsOnEnterAndBlur()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/textbox");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator("#timing-TextBox");
        var value = page.GetByTestId("timing-TextBox-value");
        await input.FillAsync("abc");
        await Expect(input).ToBeFocusedAsync();
        await Expect(value).ToHaveTextAsync("Valor confirmado:");
        await input.PressAsync("Enter");
        await Expect(value).ToHaveTextAsync("Valor confirmado: abc");
        await input.FillAsync("xyz");
        await input.BlurAsync();
        await Expect(value).ToHaveTextAsync("Valor confirmado: xyz");
    }

    [Theory]
    [InlineData("textbox", "#text-v1")]
    [InlineData("textbox", "#timing-TextBox")]
    [InlineData("formfield", "input[type=password]")]
    [InlineData("datepicker", ".omni-datepicker-input")]
    [InlineData("select", ".omni-autocomplete-input")]
    [InlineData("taginput", ".omni-taginput-entry")]
    public async Task Input_RapidEdits_PreservesCaretAfterRender(string route, string selector)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var input = page.Locator(selector).First;
        await input.FocusAsync();
        await input.EvaluateAsync("""
            e => {
                for (const value of ['1', '12', '123']) {
                    e.value = value;
                    e.dispatchEvent(new Event('input', { bubbles: true }));
                }
                e.setSelectionRange(1, 1);
            }
            """);
        // A later render in the same circuit is a barrier without moving focus.
        await page.Locator(".omni-section-code-toggle").First.DispatchEventAsync("click");
        await Expect(page.Locator(".omni-section .omni-code-block").First).ToBeAttachedAsync();
        await Expect(input).ToBeFocusedAsync();
        await Expect(input).ToHaveValueAsync("123");
        Assert.Equal(1, await input.EvaluateAsync<int>("e => e.selectionStart"));
    }
}
