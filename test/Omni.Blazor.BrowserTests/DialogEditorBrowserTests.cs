using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class DialogEditorBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("Escape")]
    [InlineData("Enter")]
    public async Task Edit_GridAndCalendarOV22_KeepsParentAndSelection(string key)
    {
        await using var context = await fixture.CreateContextAsync(width: 1000, height: 780);
        var page = await OpenAsync(context);
        var editor = page.GetByTestId("dispatch-editor");
        var select = editor.GetByRole(AriaRole.Combobox, new() { Name = "Forma de entrega" });
        await select.ClickAsync();
        var option = editor.GetByRole(AriaRole.Option, new() { Name = "Entrega local" });
        await Expect(option).ToBeInViewportAsync();
        await option.ClickAsync();
        await Expect(select).ToContainTextAsync("Entrega local");
        await select.ClickAsync();
        await Expect(select).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Keyboard.PressAsync("Escape");
        await Expect(select).ToHaveAttributeAsync("aria-expanded", "false");

        var date = editor.Locator(".omni-datepicker-input");
        await date.ClickAsync();
        await Expect(date).ToHaveAttributeAsync("aria-expanded", "true");
        await date.PressAsync(key);
        await Expect(date).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(select).ToContainTextAsync("Entrega local");
        await page.Keyboard.PressAsync("Escape");
        await Expect(editor).ToHaveCountAsync(0);
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Agendar entrega" })).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Escape_GridDayOV22_ClosesCalendarBeforeDialog()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var editor = page.GetByTestId("dispatch-editor");
        await editor.Locator(".omni-datepicker-trigger").ClickAsync();
        var day = editor.Locator(".omni-calendar-grid[tabindex='0']").First;
        await day.FocusAsync();
        await day.PressAsync("Escape");
        await Expect(editor.Locator(".omni-datepicker-input")).ToBeFocusedAsync();
        await Expect(editor.Locator(".omni-datepicker-popover")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.25)]
    public async Task Type_TouchKeyboardInsideDialogOV23_FitsAndRestoresField(double zoom)
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 390, height: 720);
        var page = await OpenAsync(context);
        var editor = page.GetByTestId("dispatch-editor");
        await editor.EvaluateAsync("(el, zoom) => el.style.zoom = zoom", zoom);
        var note = editor.GetByLabel("Observação");
        await Expect(note).ToHaveAttributeAsync("inputmode", "none");
        await note.TapAsync();
        var panel = editor.Locator(".omni-vkb-panel[data-open]");
        await Expect(panel).ToBeVisibleAsync();
        await Expect(panel).ToBeInViewportAsync(new() { Ratio = 0.99f });
        await panel.Locator("[data-vk-text='a']:visible").First.TapAsync();
        await Expect(note).ToHaveValueAsync("a");
        await page.SetViewportSizeAsync(680, 390);
        await Expect(panel).ToBeInViewportAsync(new() { Ratio = 0.99f });
        await page.Keyboard.PressAsync("Escape");
        await Expect(panel).ToHaveCountAsync(0);
        await Expect(note).ToBeFocusedAsync();
        await Expect(note).ToHaveValueAsync("a");
        await page.Keyboard.PressAsync("Escape");
        await Expect(editor).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Audit_DispatchEditorOV24_HasNoAxeViolations()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var result = await page.GetByTestId("dispatch-editor").RunAxe();
        Assert.True(result.Violations is null || !result.Violations.Any(),
            string.Join(Environment.NewLine, result.Violations?.SelectMany(violation =>
                violation.Nodes.Select(node => $"{violation.Id} {node.Html}")) ?? []));
    }

    private async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/dialog");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Agendar entrega" }).ClickAsync();
        await Expect(page.GetByTestId("dispatch-editor").GetByLabel("Referência do pedido")).ToBeFocusedAsync();
        return page;
    }
}
