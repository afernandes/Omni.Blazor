using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class VirtualKeyboardTerminalBrowserTests(BrowserFixture fixture)
{
    private async Task<ILocator> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/virtual-keyboard");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByText("Abrir terminal", new() { Exact = true }).ClickAsync();
        var terminal = page.GetByTestId("vk-terminal");
        await Expect(terminal.Locator("input")).ToHaveAttributeAsync("inputmode", "none");
        return terminal;
    }

    [Fact]
    public async Task ReadCode_ContinuousVirtualBursts_PreservesOrderAndConfirmsOnce()
    {
        await using var context = await fixture.CreateContextAsync();
        var terminal = await OpenAsync(context);
        var input = terminal.Locator("input");
        await input.FocusAsync();
        for (var i = 1; i <= 10; i++)
        {
            var code = $"00012345678{i:D2}";
            await terminal.EvaluateAsync("""
                (root, code) => {
                    for (const digit of code) root.querySelector('[data-vk-text="' + digit + '"]').click();
                    root.querySelector('[data-vk-action=Enter]').click();
                }
                """, code);
            await Expect(terminal.Locator("output strong").Last).ToHaveTextAsync(code);
            await Expect(input).ToHaveValueAsync("");
        }
        await Expect(terminal.Locator("output strong").First).ToHaveTextAsync("10");
    }

    [Fact]
    public async Task ReadCode_ScannerSuffixAndManualCorrection_PreservesFocusAndDistinctReads()
    {
        await using var context = await fixture.CreateContextAsync();
        var terminal = await OpenAsync(context);
        var input = terminal.Locator("input");
        var count = terminal.Locator("output strong").First;
        var last = terminal.Locator("output strong").Last;
        await input.FocusAsync();
        var keyboard = terminal.Page.Keyboard;
        // A keyboard-wedge scanner sends ordinary key strokes followed by Enter.
        foreach (var code in new[] { "0012345678905", "0012345678905", "AB-001" })
        {
            await keyboard.TypeAsync(code);
            await keyboard.PressAsync("Enter");
            await Expect(last).ToHaveTextAsync(code);
            await Expect(input).ToHaveValueAsync("");
            await Expect(input).ToBeFocusedAsync();
        }
        await keyboard.PressAsync("Enter");
        await Expect(count).ToHaveTextAsync("3");
        await keyboard.TypeAsync("0019");
        await terminal.Locator("[data-vk-action=Backspace]").ClickAsync();
        await terminal.Locator("[data-vk-text='2']").ClickAsync();
        await keyboard.PressAsync("Enter");
        await Expect(count).ToHaveTextAsync("4");
        await Expect(last).ToHaveTextAsync("0012");
    }

    [Fact]
    public async Task Render_TerminalTouchTargets_FitSmallScreensAndThreeDensities()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 320, height: 640);
        var terminal = await OpenAsync(context);
        foreach (var width in new[] { 320, 390, 768, 1024 })
        {
            await terminal.Page.SetViewportSizeAsync(width, 640);
            foreach (var density in new[] { "compact", "comfortable", "spacious" })
            {
                await terminal.Page.EvaluateAsync("value => document.documentElement.dataset.density = value", density);
                var buttons = terminal.Locator(".omni-vkb-key:visible");
                Assert.True(await buttons.CountAsync() >= 12);
                var invalid = await buttons.EvaluateAllAsync<string[]>("""
                    keys => keys.filter(key => {
                        const rect = key.getBoundingClientRect();
                        return rect.width < 44 || rect.height < 44 || rect.left < 0 ||
                            rect.right > innerWidth || key.scrollWidth > key.clientWidth + 1;
                    }).map(key => key.outerHTML)
                    """);
                Assert.Empty(invalid);
            }
        }
        await terminal.Locator("input").TapAsync();
        await terminal.Locator("[data-vk-text='0']").TapAsync();
        await Expect(terminal.Locator("input")).ToHaveValueAsync("0");
    }

    [Fact]
    public async Task Barcode_ShortcutsRespectSelectionAndLength_CommitOnlyCompleteGroups()
    {
        await using var context = await fixture.CreateContextAsync();
        var terminal = await OpenAsync(context);
        var input = terminal.Locator("input");
        await input.EvaluateAsync("el => el.maxLength = 4");
        await input.FillAsync("17");
        await terminal.Locator("[data-vk-text='000']").ClickAsync();
        await Expect(input).ToHaveValueAsync("17");
        await input.EvaluateAsync("el => el.setSelectionRange(0, 1)");
        await terminal.Locator("[data-vk-text='000']").ClickAsync();
        await Expect(input).ToHaveValueAsync("0007");
        await terminal.Locator("[data-vk-action=Clear]").ClickAsync();
        await Expect(input).ToHaveValueAsync("");
        await terminal.Locator("[data-vk-text='00']").ClickAsync();
        await terminal.Locator("[data-vk-action=Enter]").ClickAsync();
        await Expect(terminal.Locator("output strong").Last).ToHaveTextAsync("00");
    }
}
