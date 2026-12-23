using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class VirtualKeyboardBrowserTests(BrowserFixture fixture)
{
    private async Task<ILocator> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/virtual-keyboard");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page.Locator(".omni-vkb-scope").First;
    }

    [Fact]
    public async Task Tap_SelectionAndUnicode_ReplacesAndRemovesOneGrapheme()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true);
        var scope = await OpenAsync(context);
        var field = scope.Locator("input").First;
        await field.FillAsync("ab");
        await field.EvaluateAsync("e => e.setSelectionRange(0,1)");
        await scope.Locator("[data-vk-text=c]:visible").TapAsync();
        await Expect(field).ToHaveValueAsync("cb");
        await Expect(field).ToBeFocusedAsync();
        await field.FillAsync("ab👩‍💻");
        await scope.Locator("[data-vk-action=Backspace]:visible").TapAsync();
        await Expect(field).ToHaveValueAsync("ab");
    }
}
