using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class FundamentalControlsBrowserTests(BrowserFixture fixture)
{
    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }

    [Theory]
    [InlineData("select")]
    [InlineData("split-toggle-button")]
    [InlineData("textbox")]
    [InlineData("numeric")]
    [InlineData("datepicker")]
    [InlineData("buttons")]
    [InlineData("checkbox-switch-radio")]
    public async Task Showcase_MobileAndDesktop_KeepsDemosInsideViewport(string route)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, route);
        foreach (var (width, theme) in new[] { (360, "dark"), (1280, "light") })
        {
            await page.SetViewportSizeAsync(width, 850);
            await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
            var demos = page.Locator(".omni-section-demo");
            await Expect(demos.First).ToBeVisibleAsync();
            await page.WaitForFunctionAsync("""
                () => document.documentElement.scrollWidth <= innerWidth &&
                    Array.from(document.querySelectorAll('.omni-section-demo'))
                        .every(el => el.scrollWidth <= el.clientWidth + 1)
                """);
        }
    }

    [Fact]
    public async Task DatePicker_EscapeFromCalendar_ReturnsFocusAndAllowsReopening()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "datepicker");
        var input = page.GetByRole(AriaRole.Combobox, new() { Name = "DateOnly?", Exact = true });
        await Expect(page.Locator(".omni-section-demo label.omni-field-label:not([for])")).ToHaveCountAsync(0);
        await page.Locator(".omni-datepicker-trigger").First.ClickAsync();
        var calendar = page.Locator(".omni-datepicker-popover .omni-calendar-grid");
        await Expect(calendar).ToBeVisibleAsync();
        await calendar.PressAsync("Escape");
        await Expect(input).ToBeFocusedAsync();
        await Expect(input).ToHaveAttributeAsync("aria-expanded", "false");
        await input.PressAsync("ArrowDown");
        await Expect(calendar).ToBeVisibleAsync();
        await calendar.PressAsync("Escape");
        await Expect(input).ToBeFocusedAsync();
        await input.ClickAsync();
        await Expect(calendar).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Select_CategorySelection_RetainsAccessibleName()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "select");
        var category = page.GetByRole(AriaRole.Combobox, new() { Name = "Categoria", Exact = true });
        await category.ChooseAsync("Bebidas");
        await Expect(page.GetByRole(AriaRole.Combobox, new() { Name = "Categoria remota" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task SplitButton_NamedMenus_RestoreTriggerOnEscape()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "split-toggle-button");
        foreach (var action in new[] { "Salvar", "Exportar", "Excluir" })
        {
            var trigger = page.GetByRole(AriaRole.Button, new() { Name = $"Mais opções de {action}", Exact = true });
            await trigger.PressAsync("Enter");
            await Expect(page.Locator(".omni-menu:visible")).ToHaveCountAsync(1);
            await page.Keyboard.PressAsync("Escape");
            await Expect(trigger).ToBeFocusedAsync();
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
            await Expect(page.Locator(".omni-menu:visible")).ToHaveCountAsync(0);
        }
    }

    [Fact]
    public async Task TextBox_LabeledFields_KeepNamesWhileEditing()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "textbox");
        foreach (var name in new[] { "Texto livre", "Busca", "E-mail", "Campo pequeno", "Campo médio",
                     "Campo grande", "Texto com limpeza", "Texto com contador" })
        {
            var input = page.GetByLabel(name, new() { Exact = true });
            await input.FillAsync("teste");
            await Expect(input).ToHaveValueAsync("teste");
        }
    }

    [Fact]
    public async Task Numeric_StepperAndKeyboard_UpdateValue()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "numeric");
        var input = page.Locator("#numeric-iv");
        await page.GetByLabel("Aumentar", new() { Exact = true }).First.ClickAsync();
        await Expect(input).ToHaveValueAsync("2");
        await input.PressAsync("ArrowDown");
        await Expect(input).ToHaveValueAsync("1");
    }

    [Fact]
    public async Task Button_KeyboardActivation_BlocksRepeatedActionsWhileBusy()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "buttons");
        var button = page.GetByRole(AriaRole.Button, new() { Name = "Atualizar", Exact = true });
        await button.PressAsync("Space");
        await Expect(button).ToBeDisabledAsync();
        await Expect(button).ToHaveAttributeAsync("aria-busy", "true");
        await Expect(button).ToBeEnabledAsync();
    }

    [Fact]
    public async Task CheckBox_Space_TogglesOnlyEnabledOption()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "checkbox-switch-radio");
        var options = page.Locator(".omni-section-demo").First.GetByRole(AriaRole.Checkbox);
        await options.Nth(1).PressAsync("Space");
        await Expect(options.Nth(1)).ToBeCheckedAsync();
        await Expect(options.Nth(2)).ToBeDisabledAsync();
        await Expect(options.Nth(2)).ToBeCheckedAsync();
    }

    [Theory]
    [InlineData("buttons", "light")]
    [InlineData("buttons", "dark")]
    [InlineData("split-toggle-button", "light")]
    [InlineData("split-toggle-button", "dark")]
    public async Task DangerButton_DefaultAndHover_KeepReadableText(string route, string theme)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, route);
        await page.AddStyleTagAsync(new() { Content = "*, *::before, *::after { transition: none !important; }" });
        await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
        var button = page.Locator(".omni-section-demo").First.Locator(".omni-btn-danger:not(.omni-btn-icon)");
        await button.ScrollIntoViewIfNeededAsync();
        await page.Mouse.MoveAsync(1, 1);
        Assert.True(await ContrastAsync(button) >= 4.5);
        await button.HoverAsync();
        Assert.True(await ContrastAsync(button) >= 4.5);
    }

    // Composite the solid backgrounds of these demos in paint order, including the translucent hover color.
    private static Task<double> ContrastAsync(ILocator button) => button.EvaluateAsync<double>("""
        element => {
            const context = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
            function paint(color) {
                context.fillStyle = color;
                context.fillRect(0, 0, 1, 1);
                const [r, g, b] = context.getImageData(0, 0, 1, 1).data;
                const linear = channel => {
                    const value = channel / 255;
                    return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
                };
                return 0.2126 * linear(r) + 0.7152 * linear(g) + 0.0722 * linear(b);
            }
            const layers = [];
            for (let node = element; node; node = node.parentElement)
                layers.unshift(getComputedStyle(node).backgroundColor);
            let background = paint('white');
            for (const layer of layers) background = paint(layer);
            const text = paint(getComputedStyle(element).color);
            return (Math.max(text, background) + 0.05) / (Math.min(text, background) + 0.05);
        }
        """);
}
