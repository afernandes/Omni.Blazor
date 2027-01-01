using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class EditingRegressionBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Mount_DelayedKeyboardModule_EnablesKeysOnlyAfterAttachment()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync("**/omni-virtual-keyboard*.js*", async route =>
        {
            requested.TrySetResult();
            await release.Task;
            await route.ContinueAsync();
        });
        var scope = page.Locator(".omni-vkb-scope").Last;
        var panel = scope.Locator(".omni-vkb-panel");
        try
        {
            await page.GotoAsync($"{fixture.BaseUrl}/showcase/virtual-keyboard",
                new() { WaitUntil = WaitUntilState.DOMContentLoaded });
            await requested.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
            await Expect(panel).ToHaveAttributeAsync("aria-busy", "true");
            Assert.True(await panel.EvaluateAsync<bool>("el => el.inert"));
        }
        finally
        {
            release.TrySetResult();
        }
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(scope.Locator(".omni-vkb-panel[inert]")).ToHaveCountAsync(0);
        var field = scope.Locator("input");
        await field.FocusAsync();
        await scope.Locator(".omni-vkb-row").Nth(5).Locator("button").First.ClickAsync();
        await Expect(field).ToHaveValueAsync("1");
    }

    [Fact]
    public async Task Input_ClearableField_PreservesFocusThroughTypingClearingAndReentry()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/textbox");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var field = page.Locator("#text-v7");
        await field.FillAsync("");
        await field.FocusAsync();
        await page.Keyboard.TypeAsync("abcd");
        await Expect(field).ToHaveValueAsync("abcd");
        await Expect(field).ToBeFocusedAsync();
        await field.Locator("..").Locator(".omni-input-clear").ClickAsync();
        await Expect(field).ToHaveValueAsync("");
        await Expect(field).ToBeFocusedAsync();
        await page.Keyboard.TypeAsync("xy");
        await Expect(field).ToHaveValueAsync("xy");
    }

    [Fact]
    public async Task Mask_ComposedAndSupplementaryLetters_FormatsOnceAndDeletesAcrossSeparator()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/masked");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var field = page.GetByPlaceholder("ABC-1234", new() { Exact = true }).First;
        await Expect(field).ToHaveAttributeAsync("data-omni-mask-ready", "true");
        await field.FocusAsync();
        var intermediate = await field.EvaluateAsync<string>("""
            el => {
                el.dispatchEvent(new CompositionEvent('compositionstart', { bubbles: true }));
                el.value = 'C\u0327A\u0301𐐀1234';
                el.dispatchEvent(new InputEvent('input', { bubbles: true, isComposing: true }));
                const intermediate = el.value;
                el.dispatchEvent(new CompositionEvent('compositionend', { bubbles: true }));
                return intermediate;
            }
            """);
        Assert.Equal("C\u0327A\u0301𐐀1234", intermediate);
        await Expect(field).ToHaveValueAsync("ÇÁ𐐀-1234");
        await field.EvaluateAsync("el => el.setSelectionRange(5, 5)");
        await page.Keyboard.PressAsync("Backspace");
        await Expect(field).ToHaveValueAsync("ÇÁ");
        await page.Keyboard.PressAsync("Control+z");
        await Expect(field).ToHaveValueAsync("ÇÁ𐐀-1234");
    }

    [Fact]
    public async Task Editor_SavedRangeAndReplacedContent_DoesNotRestoreStaleSelection()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/html-editor");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var editor = page.Locator(".omni-he-content[contenteditable=true][aria-busy=false]").First;
        await editor.FocusAsync();
        var result = await editor.EvaluateAsync<bool[]>("""
            async el => {
                const url = performance.getEntriesByType('resource').find(r => r.name.includes('/omni-data.')).name;
                const { invoke } = await import(url);
                const probe = document.createElement('div');
                probe.contentEditable = 'true';
                document.body.append(probe);
                try {
                    const call = (method, ...args) => invoke('htmlEditor' + method, [probe, ...args]);
                    call('Create', { invokeMethodAsync: async () => {} }, []);
                    call('SetHtml', 'first');
                    probe.focus();
                    const selection = getSelection();
                    const range = document.createRange();
                    range.selectNodeContents(probe);
                    selection.removeAllRanges();
                    selection.addRange(range);
                    call('SaveSelection');
                    range.collapse(true);
                    call('RestoreSelection');
                    const restored = selection.toString() === 'first';
                    call('SaveSelection');
                    call('SetHtml', 'second');
                    el.focus();
                    call('RestoreSelection');
                    const outside = document.activeElement === el;
                    call('Destroy');
                    call('Destroy');
                    return [restored, outside, !probe.__omniRange && !probe.__omniInput && !probe.__omniPaste];
                } finally {
                    probe.remove();
                }
            }
            """);
        Assert.Equal([true, true, true], result);
    }

    [Fact]
    public async Task Render_FormValidationExamples_PreservesHeadingOrder()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/form-validation");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "DataAnnotations no Model", Level = 2 }))
            .ToBeVisibleAsync();
        var result = await page.RunAxe();
        Assert.DoesNotContain(result.Violations, rule => rule.Id == "heading-order");
    }
}
