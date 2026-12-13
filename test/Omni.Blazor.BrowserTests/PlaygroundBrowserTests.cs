using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class PlaygroundBrowserTests(BrowserFixture fixture)
{
    private async Task<ILocator> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/playground");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page.GetByTestId("catalog-playground");
    }

    private static async Task SelectAsync(ILocator panel, string name)
    {
        await panel.GetByRole(AriaRole.Combobox, new() { Name = "Componente", Exact = true }).SelectOptionAsync("Omni" + name);
        await Expect(panel.Locator("textarea[readonly]").Last).ToHaveValueAsync(
            new System.Text.RegularExpressions.Regex($"^<Omni{name}(?: |>)"));
    }

    [Theory]
    [InlineData("rtl")]
    [InlineData("ltr")]
    public async Task SkipLink_NarrowViewport_StaysWithinPageOnFocus(string direction)
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var page = panel.Page;
        await page.SetViewportSizeAsync(320, 900);
        await page.EvaluateAsync("dir => document.documentElement.dir = dir", direction);
        var link = page.Locator(".omni-skip-link").First;
        await Expect(link).Not.ToBeInViewportAsync();
        Assert.True(await page.EvaluateAsync<bool>(
            "document.documentElement.scrollWidth <= document.documentElement.clientWidth"));
        await link.FocusAsync();
        await Expect(link).ToBeInViewportAsync();
        await Expect(link).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Render_DirectPreviews_ShowsLiveComponents()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        string[] names =
        [
            "Button", "Alert", "Badge", "Progress", "Stat", "Card", "Spinner", "Switch", "CheckBox",
            "TextBox", "TextArea", "Slider", "Rating", "QtyStepper", "ToggleButton", "Chip", "Pagination",
            "ProgressCircular", "Avatar", "EmptyState", "StatusBadge", "Kbd", "Skeleton", "Eyebrow",
            "Banner", "Label", "Stack", "Row", "Container", "Brand", "Markdown"
        ];
        foreach (var name in names)
        {
            await SelectAsync(panel, name);
            await Expect(panel.Locator(".preview [class*='omni-']").First).ToBeAttachedAsync();
        }
        await SelectAsync(panel, "DataGrid");
        await Expect(panel.Locator(".preview")).ToContainTextAsync("demonstração do componente");
        var frame = panel.Locator("iframe");
        await Expect(frame).ToHaveCountAsync(0);
        await panel.GetByRole(AriaRole.Button, new() { Name = "Abrir demonstração aqui" }).ClickAsync();
        await Expect(frame).ToHaveAttributeAsync("title", "Demonstração de OmniDataGrid");
        await Expect(panel.FrameLocator("iframe").Locator("h1").First).ToBeVisibleAsync(new() { Timeout = 15000 });
        await SelectAsync(panel, "Button");
        await Expect(frame).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Edit_PreviewAndProperties_SynchronizesCodeAndResetsState()
    {
        await using var context = await fixture.CreateContextAsync();
        var panel = await OpenAsync(context);
        var preview = panel.Locator(".preview");
        var fields = panel.Locator(".fields");
        var value = fields.GetByLabel("Value", new() { Exact = true });
        foreach (var name in new[] { "Switch", "CheckBox" })
        {
            await SelectAsync(panel, name);
            var input = preview.GetByRole(AriaRole.Checkbox);
            await input.PressAsync("Space");
            await Expect(value).ToBeCheckedAsync();
            await Expect(panel.Locator("output")).ToContainTextAsync("ValueChanged");
            Assert.Contains("Value=\"true\"", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
            await fields.GetByLabel("Disabled", new() { Exact = true }).CheckAsync();
            await Expect(input).ToBeDisabledAsync();
            await panel.GetByRole(AriaRole.Button, new() { Name = "Restaurar" }).ClickAsync();
            await Expect(input).ToBeEnabledAsync();
            await Expect(input).Not.ToBeCheckedAsync();
        }
        foreach (var name in new[] { "TextBox", "TextArea" })
        {
            await SelectAsync(panel, name);
            var input = preview.GetByLabel("Texto de exemplo");
            await input.FillAsync("<pedido>");
            await Expect(value).ToHaveValueAsync("<pedido>");
            Assert.Contains("&lt;pedido&gt;", await panel.Locator("textarea[readonly]").Last.InputValueAsync());
            await value.FillAsync("Cliente");
            await Expect(input).ToHaveValueAsync("Cliente");
        }
        await SelectAsync(panel, "QtyStepper");
        await preview.Locator("button").Last.ClickAsync();
        await Expect(value).ToHaveValueAsync("3");
        await SelectAsync(panel, "ToggleButton");
        await preview.Locator("button").ClickAsync();
        await Expect(fields.GetByLabel("Active", new() { Exact = true })).ToBeCheckedAsync();
    }
}
