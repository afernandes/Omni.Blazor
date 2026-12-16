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
}
