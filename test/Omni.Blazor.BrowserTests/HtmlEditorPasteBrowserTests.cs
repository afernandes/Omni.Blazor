using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class HtmlEditorPasteBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Paste_FormattedFragment_KeepsContentAndDropsUnsupportedAttributes()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/html-editor");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var editor = page.Locator(".omni-he-content[contenteditable=true][aria-busy=false]").First;
        await editor.FocusAsync();
        await editor.EvaluateAsync("""
            el => {
                const range = document.createRange();
                range.selectNodeContents(el);
                range.collapse(false);
                const selection = window.getSelection();
                selection.removeAllRanges();
                selection.addRange(range);
                const data = new DataTransfer();
                data.setData('text/html', 'outside<!--StartFragment--><strong data-custom="demo">OmniPaste</strong><!--EndFragment-->outside');
                const event = new Event('paste', { bubbles: true, cancelable: true });
                Object.defineProperty(event, 'clipboardData', { value: data });
                el.dispatchEvent(event);
                if (!event.defaultPrevented) throw new Error('Paste was not handled');
            }
            """);
        await Expect(editor).ToContainTextAsync("OmniPaste");
        await Expect(editor).Not.ToContainTextAsync("outside");
        await Expect(editor.Locator("[data-custom]")).ToHaveCountAsync(0);
        await Expect(editor.Locator("strong,b").Filter(new() { HasText = "OmniPaste" }).First).ToBeAttachedAsync();
        await page.Keyboard.PressAsync("Control+z");
        await Expect(editor).Not.ToContainTextAsync("OmniPaste");
        await page.Keyboard.PressAsync("Control+Shift+z");
        await Expect(editor).ToContainTextAsync("OmniPaste");
        await Expect(page.Locator(".omni-he-select").First).ToHaveAttributeAsync("aria-label",
            (await page.Locator(".omni-he-select").First.GetAttributeAsync("title"))!);
    }
}
