using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class InputTimingBrowserTests(BrowserFixture fixture)
{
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
