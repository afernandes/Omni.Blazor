using Deque.AxeCore.Playwright;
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
        await Expect(number).ToHaveAccessibleNameAsync("Quantidade");
        await Expect(scope.Locator("input[type=password]")).ToHaveAccessibleNameAsync("Senha de exemplo");
        await Expect(scope.Locator("div[aria-label='Quantidade'], div[aria-label='Senha de exemplo']")).ToHaveCountAsync(0);
        await number.FocusAsync();
        await number.SelectTextAsync();
        await scope.Locator("[data-vk-pad=decimal] [data-vk-text='2']").ClickAsync();
        var mask = scope.Locator("[data-omni-mask]");
        await mask.FocusAsync();
        await Expect(scope.Locator("[data-vk-result]")).ToContainTextAsync("2 |");
        foreach (char digit in "0123")
            await scope.Locator($"[data-vk-text='{digit}']:visible").ClickAsync();
        await Expect(mask).ToHaveValueAsync("01-23");
        await Expect(scope.Locator("[data-vk-result]")).ToContainTextAsync("0123");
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
        await field.EvaluateAsync("""
            async input => {
                const sibling = document.createElement('span');
                input.after(sibling);
                await new Promise(requestAnimationFrame);
                sibling.remove();
            }
            """);
        await Expect(panel).ToBeHiddenAsync();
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
        // The responsive showcase collapses its sidebar after interactive navigation.
        // Measure the actual controls after the transition, not the initial off-screen frame.
        await BrowserFixture.PositionControlAsync(keys.First);
        await scope.Page.WaitForFunctionAsync(
            "key => key.getBoundingClientRect().width >= 24",
            await keys.First.ElementHandleAsync(),
            new() { Timeout = 5000 });
        var sizes = await keys.EvaluateAllAsync<double[][]>("""
            keys => keys.map(key => {
                const rect = key.getBoundingClientRect();
                return [rect.width, rect.height, rect.left, rect.right];
            })
            """);
        Assert.NotEmpty(sizes);
        Assert.All(sizes, size =>
        {
            Assert.InRange(size[0], 24, width);
            Assert.InRange(size[1], 44, 800);
            Assert.InRange(size[2], 0, width);
            Assert.InRange(size[3], 0, width);
        });
        await scope.Locator("textarea").FocusAsync();
        var shift = scope.Locator("[data-vk-action=Shift]:visible");
        await shift.PressAsync("Space");
        await Expect(shift).ToHaveAttributeAsync("aria-pressed", "true");
        await scope.Locator("[data-vk-text=a]:visible").PressAsync("Enter");
        await Expect(scope.Locator("textarea")).ToHaveValueAsync("A");
        await Expect(shift).ToHaveAttributeAsync("aria-pressed", "false");
    }

    [Fact]
    public async Task Tap_ReadOnlyOrCancelledEdit_LeavesValueAndSiblingScopeUntouched()
    {
        await using var context = await fixture.CreateContextAsync();
        var scope = await OpenAsync(context);
        var field = scope.Locator("input").First;
        var key = scope.Locator("[data-vk-text=a]:visible");
        await field.FocusAsync();
        await field.EvaluateAsync("e => e.addEventListener('beforeinput', ev => ev.preventDefault(), { once: true })");
        await key.ClickAsync();
        await Expect(field).ToHaveValueAsync("");
        await field.EvaluateAsync("e => e.readOnly = true");
        await key.ClickAsync();
        await Expect(field).ToHaveValueAsync("");
        await Expect(scope.Locator("textarea")).ToHaveValueAsync("");
        await Expect(scope.Page.Locator(".omni-vkb-scope").Nth(1).Locator("input")).ToHaveValueAsync("");
    }

    [Theory]
    [InlineData("Top")]
    [InlineData("Bottom")]
    public async Task Placement_Docked_StaysInsideViewportAndClosesOutside(string placement)
    {
        await using var context = await fixture.CreateContextAsync(width: 900, height: 800);
        var first = await OpenAsync(context);
        var page = first.Page;
        await page.GetByRole(AriaRole.Combobox, new() { Name = "Posição" }).ClickAsync();
        await page.GetByRole(AriaRole.Option, new() { Name = placement, Exact = true }).ClickAsync();
        var scope = page.Locator(".omni-vkb-scope").Last;
        var panel = scope.Locator($"[data-placement={placement}]");
        await Expect(panel).ToBeHiddenAsync();
        await scope.Locator("input").ClickAsync();
        await Expect(panel).ToBeInViewportAsync();
        var box = await panel.BoundingBoxAsync();
        Assert.NotNull(box);
        Assert.InRange(placement == "Top" ? box.Y : 800 - box.Y - box.Height, 0, 10);
        await first.Locator("textarea").FocusAsync();
        await Expect(panel).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Layout_CombinedAndAzerty_ChangesRowsWithoutLosingText()
    {
        await using var context = await fixture.CreateContextAsync(width: 1366, height: 900);
        var first = await OpenAsync(context);
        var page = first.Page;
        var scope = page.Locator(".omni-vkb-scope").Last;
        var field = scope.Locator("input");
        await field.FocusAsync();
        var rows = scope.Locator(".omni-vkb-row");
        await Expect(rows).ToHaveCountAsync(9);
        Assert.True(await rows.EvaluateAllAsync<bool>(
            "rows => rows[5].getBoundingClientRect().left >= rows[0].getBoundingClientRect().right"));
        await rows.Nth(5).Locator("button").First.ClickAsync();
        await Expect(field).ToHaveValueAsync("1");
        await page.GetByRole(AriaRole.Combobox, new() { Name = "Layout", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Option, new() { Name = "Azerty", Exact = true }).ClickAsync();
        await Expect(rows).ToHaveCountAsync(5);
        await field.FocusAsync();
        await rows.Nth(1).Locator("button").First.ClickAsync();
        await Expect(field).ToHaveValueAsync("1a");
    }

    [Theory]
    [InlineData("Abrir diálogo")]
    [InlineData("Abrir painel lateral")]
    public async Task Escape_NestedPopover_ClosesKeyboardBeforeParent(string trigger)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = (await OpenAsync(context)).Page;
        await page.GetByRole(AriaRole.Button, new() { Name = trigger, Exact = true }).ClickAsync();
        var field = page.GetByPlaceholder("Referência", new() { Exact = true });
        await field.ClickAsync();
        var panel = page.Locator(".omni-vkb-panel[data-open]");
        await Expect(panel).ToBeVisibleAsync();
        await panel.Locator("[data-vk-text=a]:visible").ClickAsync();
        await field.PressAsync("Escape");
        await Expect(panel).ToHaveCountAsync(0);
        await Expect(field).ToBeFocusedAsync();
        await page.GetByText("Adicionar detalhe", new() { Exact = true }).ClickAsync();
        var detail = page.GetByPlaceholder("Detalhe", new() { Exact = true });
        await detail.ClickAsync();
        await panel.Locator("[data-vk-text=b]:visible").ClickAsync();
        await detail.PressAsync("Escape");
        await Expect(panel).ToHaveCountAsync(0);
        await Expect(detail).ToHaveValueAsync("b");
        await detail.PressAsync("Escape");
        await Expect(detail).ToBeHiddenAsync();
        await Expect(field).ToHaveValueAsync("a");
    }

    [Fact]
    public async Task Suppression_Toggle_RestoresModeAndKeepsDecimalPad()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true);
        var scope = await OpenAsync(context);
        var number = scope.Locator(".omni-numeric-input");
        var toggle = scope.Page.GetByText("Solicitar ocultação do teclado nativo", new() { Exact = true });
        await Expect(number).ToHaveAttributeAsync("inputmode", "decimal");
        await toggle.ClickAsync();
        await Expect(number).ToHaveAttributeAsync("inputmode", "none");
        await number.FocusAsync();
        await Expect(scope.Locator("[data-vk-pad=decimal]")).ToBeVisibleAsync();
        await Expect(scope.Page.Locator(".omni-vkb-scope").Nth(1).Locator("input"))
            .Not.ToHaveAttributeAsync("inputmode", "none");
        await toggle.ClickAsync();
        await Expect(number).ToHaveAttributeAsync("inputmode", "decimal");
    }

    [Fact]
    public async Task Press_RapidEdits_DeliversOrderedTextAndOnlyOneInputPerKey()
    {
        await using var context = await fixture.CreateContextAsync();
        var scope = await OpenAsync(context);
        var field = scope.Locator("input").First;
        await field.FocusAsync();
        const string text = "abc123abc123abc123";
        var edits = await scope.EvaluateAsync<int>("""
            (root, text) => {
                let count = 0;
                const onInput = () => count++;
                root.addEventListener('input', onInput);
                try {
                    for (const ch of text)
                        root.querySelector('[data-vk-pad=text] [data-vk-text="' + ch + '"]').click();
                    return count;
                } finally {
                    root.removeEventListener('input', onInput);
                }
            }
            """, text);
        Assert.Equal(text.Length, edits);
        await Expect(scope.Locator("[data-vk-name]")).ToHaveTextAsync(text);
        await Expect(field).ToHaveValueAsync(text);
    }

    [Fact]
    public async Task Hold_Backspace_RepeatsAndStopsOnReleaseWithoutExtraClick()
    {
        await using var context = await fixture.CreateContextAsync();
        var scope = await OpenAsync(context);
        var field = scope.Locator("input").First;
        await field.FillAsync("abcdefghijklmnopqrst");
        var key = scope.Locator("[data-vk-action=Backspace]:visible");
        await key.HoverAsync();
        await scope.Page.Mouse.DownAsync();
        try
        {
            await scope.Page.WaitForFunctionAsync("el => el.value.length <= 18", await field.ElementHandleAsync());
            await field.EvaluateAsync("""
                el => window.addEventListener('pointerup', () => el.dataset.released = el.value, { once: true })
                """);
        }
        finally
        {
            await scope.Page.Mouse.UpAsync();
        }
        var released = await field.GetAttributeAsync("data-released");
        Assert.False(string.IsNullOrEmpty(released));
        await Expect(scope.Locator("[data-vk-name]")).ToHaveTextAsync(released!);
        await key.ClickAsync();
        await Expect(field).ToHaveValueAsync(released![..^1]);
    }

    [Fact]
    public async Task EditingKeys_CapsArrowsAndTab_RespectGraphemesAndFieldBoundaries()
    {
        await using var context = await fixture.CreateContextAsync();
        var scope = await OpenAsync(context);
        var field = scope.Locator("input").First;
        var caps = scope.Locator("[data-vk-action=Caps]");
        await field.FillAsync("a👩‍💻");
        await scope.Locator("[data-vk-action=Left]").ClickAsync();
        await caps.ClickAsync();
        await Expect(caps).ToHaveAttributeAsync("aria-pressed", "true");
        await scope.Locator("[data-vk-text=b]:visible").ClickAsync();
        await scope.Locator("[data-vk-action=Right]").ClickAsync();
        await scope.Locator("[data-vk-text=c]:visible").ClickAsync();
        await Expect(field).ToHaveValueAsync("aB👩‍💻C");
        await scope.Locator("[data-vk-action=Next]").ClickAsync();
        await Expect(scope.Locator("textarea")).ToBeFocusedAsync();
        await Expect(caps).ToHaveAttributeAsync("aria-pressed", "false");
        await scope.Locator("[data-vk-action=Previous]").ClickAsync();
        await Expect(field).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData("light", "ltr")]
    [InlineData("dark", "rtl")]
    public async Task Panel_ThemesDensitiesAndDirection_PreservesContrastFocusAndKeyBounds(string theme, string direction)
    {
        await using var context = await fixture.CreateContextAsync(width: 1024, height: 960);
        var scope = await OpenAsync(context);
        var panel = scope.Locator(".omni-vkb-panel");
        var field = scope.Locator("input").First;
        await field.FillAsync("abc");
        await scope.EvaluateAsync("""
            (el, args) => {
                document.documentElement.dataset.theme = args.theme;
                el.dir = args.direction;
            }
            """, new { theme, direction });
        var arrow = direction == "rtl" ? "Right" : "Left";
        await scope.Locator($"[data-vk-action={arrow}]").ClickAsync();
        Assert.Equal(2, await field.EvaluateAsync<int>("el => el.selectionStart"));
        var caps = scope.Locator("[data-vk-action=Caps]");
        await caps.PressAsync("Space");
        await Expect(caps).ToBeFocusedAsync();
        await Expect(caps).ToHaveAttributeAsync("aria-pressed", "true");
        foreach (var density in new[] { "compact", "comfortable", "spacious" })
        {
            await panel.EvaluateAsync("(_, density) => document.documentElement.dataset.density = density", density);
            await BrowserFixture.PositionControlAsync(caps);
            await Expect(panel).ToHaveCSSAsync("direction", direction);
            var clipped = await panel.Locator("button:visible").EvaluateAllAsync<string[]>("""
                keys => keys.filter(key => {
                    const r = key.getBoundingClientRect();
                    return r.width < 24 || r.height < 44 || r.left < 0 || r.right > innerWidth ||
                        key.scrollWidth > key.clientWidth + 1;
                }).map(key => key.textContent)
                """);
            Assert.Empty(clipped);
            if (Environment.GetEnvironmentVariable("OMNI_VK_SCREENSHOTS") is { Length: > 0 } folder)
                await panel.ScreenshotAsync(new() { Path = Path.Combine(folder, $"{theme}-{direction}-{density}.png") });
        }
        var row = panel.Locator("[data-vk-pad=text] .omni-vkb-row").Nth(1);
        await Expect(row).ToHaveCSSAsync("direction", "ltr");
        Assert.True(await row.EvaluateAsync<bool>(
            "el => el.firstElementChild.getBoundingClientRect().x < el.lastElementChild.getBoundingClientRect().x"));
        var report = await panel.RunAxe();
        Assert.Empty(report.Violations.Select(rule => rule.Id));
    }

    [Fact]
    public async Task Hold_CancelledBeforeDelay_LeavesBothFieldsUntouched()
    {
        await using var context = await fixture.CreateContextAsync();
        var scope = await OpenAsync(context);
        var field = scope.Locator("input").First;
        await field.FillAsync("abc");
        await scope.Locator("[data-vk-action=Backspace]:visible").EvaluateAsync("""
            async key => {
                const init = { bubbles: true, pointerId: 8, isPrimary: true, button: 0 };
                key.dispatchEvent(new PointerEvent('pointerdown', init));
                key.dispatchEvent(new PointerEvent('pointercancel', init));
                await new Promise(resolve => setTimeout(resolve, 650));
            }
            """);
        await Expect(field).ToHaveValueAsync("abc");
        await Expect(scope.Locator("textarea")).ToHaveValueAsync("");
    }

    [Fact]
    public async Task MoveField_PositiveTabIndex_FollowsNativeOrderInBothDirections()
    {
        await using var context = await fixture.CreateContextAsync();
        var scope = await OpenAsync(context);
        var first = scope.Locator("input").First;
        var notes = scope.Locator("textarea");
        var code = scope.GetByPlaceholder("00-00", new() { Exact = true });
        await first.EvaluateAsync("el => el.tabIndex = 1");
        await notes.EvaluateAsync("el => el.tabIndex = -1");
        await code.EvaluateAsync("el => el.tabIndex = 2");
        await first.FocusAsync();
        await scope.Page.Keyboard.PressAsync("Tab");
        await Expect(code).ToBeFocusedAsync();
        await scope.Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(first).ToBeFocusedAsync();
        await scope.Locator("[data-vk-action=Next]").ClickAsync();
        await Expect(code).ToBeFocusedAsync();
        await scope.Locator("[data-vk-action=Previous]").ClickAsync();
        await Expect(first).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData("beforeinput", "", "0")]
    [InlineData("input", "a", "1")]
    [InlineData("change", "a", "1")]
    public async Task Press_FocusChangesDuringCallback_DoesNotRedirectEditOrEnter(
        string trigger, string expected, string commits)
    {
        await using var context = await fixture.CreateContextAsync();
        var scope = await OpenAsync(context);
        var field = scope.Locator("input").First;
        var notes = scope.Locator("textarea");
        await field.FocusAsync();
        await scope.EvaluateAsync("""
            (root, trigger) => {
                const first = root.querySelector('input');
                const second = root.querySelector('textarea');
                root.dataset.commits = root.dataset.redirects = '0';
                first.addEventListener('change', () => root.dataset.commits = String(+root.dataset.commits + 1));
                second.addEventListener('keydown', e => {
                    if (e.key === 'Enter') root.dataset.redirects = '1';
                });
                second.addEventListener('change', () => root.dataset.redirects = '1');
                first.addEventListener(trigger, () => second.focus(), { once: true });
            }
            """, trigger);
        await scope.Locator("[data-vk-text=a]:visible").ClickAsync();
        if (trigger == "change")
            await scope.Locator("[data-vk-action=Enter]:visible").First.ClickAsync();
        await Expect(notes).ToBeFocusedAsync();
        await notes.BlurAsync();
        await Expect(field).ToHaveValueAsync(expected);
        await Expect(notes).ToHaveValueAsync("");
        await Expect(scope).ToHaveAttributeAsync("data-commits", commits);
        await Expect(scope).ToHaveAttributeAsync("data-redirects", "0");
    }
}
