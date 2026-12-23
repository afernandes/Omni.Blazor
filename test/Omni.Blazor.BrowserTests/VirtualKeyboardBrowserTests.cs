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

    [Fact]
    public async Task Focus_ChangesTarget_PreservesOtherFieldsAndLineBreaks()
    {
        await using var context = await fixture.CreateContextAsync();
        var scope = await OpenAsync(context);
        var notes = scope.Locator("textarea");
        await notes.FocusAsync();
        await scope.Locator("[data-vk-text=a]:visible").ClickAsync();
        await scope.Locator("[data-vk-action=Enter]:visible").First.ClickAsync();
        await Expect(notes).ToHaveValueAsync("a\n");
        var password = scope.Locator("input[type=password]");
        await password.FocusAsync();
        await scope.Locator("[data-vk-text=b]:visible").ClickAsync();
        await Expect(password).ToHaveValueAsync("b");
        await Expect(notes).ToHaveValueAsync("a\n");
    }

    [Fact]
    public async Task Tap_NumericAndMask_UsesFieldParsers()
    {
        await using var context = await fixture.CreateContextAsync();
        var scope = await OpenAsync(context);
        var number = scope.Locator(".omni-numeric-input");
        await number.FocusAsync();
        await number.SelectTextAsync();
        await scope.Locator("[data-vk-pad=decimal] [data-vk-text='2']").ClickAsync();
        var mask = scope.Locator("[data-omni-mask]");
        await mask.FocusAsync();
        await Expect(scope.Locator("output")).ToContainTextAsync("2 |");
        foreach (char digit in "0123")
            await scope.Locator($"[data-vk-text='{digit}']:visible").ClickAsync();
        await Expect(mask).ToHaveValueAsync("01-23");
        await Expect(scope.Locator("output")).ToContainTextAsync("0123");
    }

    [Fact]
    public async Task Placement_Auto_OpensAndRestoresFocus()
    {
        await using var context = await fixture.CreateContextAsync(width: 390, height: 800);
        var first = await OpenAsync(context);
        var panel = first.Page.Locator(".omni-vkb-panel[data-placement=Auto]");
        var field = first.Page.Locator(".omni-vkb-scope").Nth(1).Locator("input");
        await Expect(panel).ToBeHiddenAsync();
        await field.ClickAsync();
        await Expect(panel).ToBeInViewportAsync();
        await field.PressAsync("Escape");
        await Expect(panel).ToBeHiddenAsync();
        await Expect(field).ToBeFocusedAsync();
        await field.ClickAsync();
        await panel.Locator("[data-vk-action=Close]").ClickAsync();
        await Expect(panel).ToBeHiddenAsync();
        await Expect(field).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(320)]
    [InlineData(360)]
    public async Task Render_NarrowScreen_PreservesKeySpacingAndAccessibleModifiers(int width)
    {
        await using var context = await fixture.CreateContextAsync(width: width, height: 800);
        var scope = await OpenAsync(context);
        var keys = scope.Locator("[data-vk-pad=text] button");
        Assert.True(await keys.EvaluateAllAsync<bool>("""
            keys => keys.length > 0 && keys.every(key => {
                const rect = key.getBoundingClientRect();
                return rect.height >= 44 && rect.width >= 24 && rect.left >= 0 && rect.right <= innerWidth;
            })
            """));
        await scope.Locator("textarea").FocusAsync();
        var shift = scope.Locator("[data-vk-action=Shift]:visible");
        await shift.PressAsync("Space");
        await Expect(shift).ToHaveAttributeAsync("aria-pressed", "true");
        await scope.Locator("[data-vk-text=a]:visible").PressAsync("Enter");
        await Expect(scope.Locator("textarea")).ToHaveValueAsync("A");
        await Expect(shift).ToHaveAttributeAsync("aria-pressed", "false");
    }
}
