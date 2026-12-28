using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ChoiceKeyboardBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("Mesa")]
    [InlineData("Mesas")]
    public async Task ListBox_EndAndHome_RevealsOptionWithoutMovingPage(string name)
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await OpenAsync(context);
        var list = page.GetByRole(AriaRole.Listbox, new() { Name = name, Exact = true });
        await list.FocusAsync();
        await BrowserFixture.PositionControlAsync(list);
        await Expect(list).ToBeInViewportAsync();
        var top = await list.EvaluateAsync<double>("el => el.getBoundingClientRect().top");
        foreach (var key in new[] { "End", "Home" })
        {
            await list.PressAsync(key);
            var options = list.GetByRole(AriaRole.Option);
            var current = key == "End" ? options.Last : options.First;
            await Expect(list).ToHaveAttributeAsync("aria-activedescendant", (await current.GetAttributeAsync("id"))!);
            await Expect(current).ToBeInViewportAsync(new() { Ratio = 0.98f });
            await Expect(list).ToBeFocusedAsync();
            // A wheel gesture can hide the active item without changing its ID.
            await list.EvaluateAsync("e => e.scrollTop = e.scrollTop ? 0 : e.scrollHeight");
            await Expect(current).Not.ToBeInViewportAsync();
            await page.Keyboard.PressAsync(key);
            await Expect(current).ToBeInViewportAsync(new() { Ratio = 0.98f });
            Assert.InRange(await list.EvaluateAsync<double>("el => el.getBoundingClientRect().top"), top - 1, top + 1);
        }
    }

    [Theory]
    [InlineData("Categorias de pizza", "Space", false)]
    [InlineData("Bairros", "Enter", true)]
    [InlineData("Bairros da consulta remota", "ArrowDown", true)]
    public async Task MultiSelect_KeyboardOpenAndEscape_ManagesFocusAndSelection(string name, string key, bool searchable)
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await OpenAsync(context);
        var trigger = page.GetByRole(AriaRole.Combobox, new() { Name = name, Exact = true });
        await trigger.EvaluateAsync("e => e.scrollIntoView({block:'center', behavior:'instant'})");
        await trigger.PressAsync(key);
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        var dialog = page.Locator(".omni-popover:has(.omni-multiselect-popover)");
        await Expect(dialog).ToBeVisibleAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-controls", (await dialog.GetAttributeAsync("id"))!);
        var list = dialog.GetByRole(AriaRole.Listbox, new() { Name = name, Exact = true });
        await Expect(list).ToBeVisibleAsync();
        if (searchable)
        {
            await Expect(dialog.Locator("input")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("ArrowDown");
        }
        await Expect(list).ToBeFocusedAsync();
        var option = list.GetByRole(AriaRole.Option).First;
        await page.Keyboard.PressAsync("End");
        await Expect(list.GetByRole(AriaRole.Option).Last).ToBeInViewportAsync();
        await Expect(list).ToBeFocusedAsync();
        await list.PressAsync("Home");
        await Expect(option).ToBeInViewportAsync();
        var selected = await option.GetAttributeAsync("aria-selected");
        await list.PressAsync("Space");
        await Expect(option).ToHaveAttributeAsync("aria-selected", selected == "true" ? "false" : "true");
        await trigger.EvaluateAsync("""
            trigger => {
                const id = trigger.getAttribute("aria-controls");
                const watcher = new MutationObserver(() => {
                    if (document.getElementById(id)) return;
                    watcher.disconnect();
                    trigger.dataset.closedTogether = String(!trigger.hasAttribute("aria-controls")
                        && trigger.getAttribute("aria-expanded") === "false");
                });
                watcher.observe(document.body, { childList: true, subtree: true });
            }
            """);
        await page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(trigger).ToHaveAttributeAsync("data-closed-together", "true");
        await Expect(trigger).ToBeFocusedAsync();
        Assert.Null(await trigger.GetAttributeAsync("aria-controls"));
    }

    private async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/selection-extras");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }

    [Fact]
    public async Task KeyDown_SelectVisibleSL06_PreservesListFocusAndDocumentSelection()
    {
        await using var context = await fixture.CreateContextAsync(width: 360, height: 800);
        var page = await OpenAsync(context);
        var list = page.GetByRole(AriaRole.Listbox, new() { Name = "Mesas", Exact = true });
        await Expect(list).ToHaveAttributeAsync("aria-keyshortcuts", "Control+A Meta+A");
        await list.FocusAsync();
        Assert.True(await page.EvaluateAsync<bool>("getSelection().isCollapsed"));
        var selected = list.Locator("[role=option][aria-selected=true]:not([aria-disabled=true])");
        var enabled = list.Locator("[role=option]:not([aria-disabled=true])");
        var count = await enabled.CountAsync();
        Assert.True(count > 0);
        if (await selected.CountAsync() == count)
        {
            await list.PressAsync("Control+a");
            await Expect(selected).ToHaveCountAsync(0);
        }
        await list.PressAsync("Control+a");
        await Expect(selected).ToHaveCountAsync(count);
        await Expect(list).ToBeFocusedAsync();
        Assert.True(await page.EvaluateAsync<bool>("getSelection().isCollapsed"));
        await list.PressAsync("Meta+a");
        await Expect(selected).ToHaveCountAsync(0);
    }
}
