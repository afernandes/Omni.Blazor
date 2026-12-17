using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class MaskedInputBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Input_TwoEditsInOneTurn_FormatsBeforeNextEditAndKeepsCaret()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var input = page.GetByPlaceholder("000.000.000-00", new() { Exact = true }).First;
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
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/masked");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }
}
