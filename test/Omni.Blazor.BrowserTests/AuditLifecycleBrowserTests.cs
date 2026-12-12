using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public class AuditLifecycleBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task MediaQuery_QueryRemoved_DetachesBrowserListener()
    {
        await using var context = await fixture.CreateContextAsync();
        await context.AddInitScriptAsync("""
            const original = window.matchMedia.bind(window);
            window.queryBalance = 0;
            window.matchMedia = query => {
                const media = original(query);
                if (query === '(min-width: 417px)') {
                    for (const [name, delta] of [['addEventListener', 1], ['removeEventListener', -1]]) {
                        const invoke = media[name].bind(media);
                        media[name] = (...args) => { window.queryBalance += delta; return invoke(...args); };
                    }
                }
                return media;
            };
            """);
        var page = await OpenAsync(context, "audit-regressions");
        await Assertions.Expect(page.GetByTestId("media-result")).ToHaveTextAsync("yes");
        Assert.Equal(1, await page.EvaluateAsync<int>("window.queryBalance"));
        await page.GetByTestId("stop-media").ClickAsync();
        await Assertions.Expect(page.GetByTestId("media-result")).ToHaveTextAsync("no");
        await page.WaitForFunctionAsync("window.queryBalance === 0");
    }

    [Fact]
    public async Task TimeZone_Midnight_ShiftsSeparatorAndTodayMarker()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "audit-regressions");
        var root = page.GetByTestId("time-zone");
        var dates = root.Locator(".omni-chat-date");
        var marker = root.Locator(".omni-gantt-today-line");
        await Assertions.Expect(dates).ToHaveCountAsync(1);
        await Assertions.Expect(root.Locator(".omni-chat-time").Last).ToHaveTextAsync("22:00");
        await Assertions.Expect(marker).ToHaveAttributeAsync("style", "left:44px;");
        await page.GetByTestId("change-zone").ClickAsync();
        await Assertions.Expect(dates).ToHaveCountAsync(2);
        await Assertions.Expect(root.Locator(".omni-chat-time").Last).ToHaveTextAsync("01:00");
        await Assertions.Expect(marker).ToHaveAttributeAsync("style", "left:50px;");
        await page.GetByTestId("change-dst").ClickAsync();
        await Assertions.Expect(root.Locator(".omni-chat-time").First).ToHaveTextAsync("01:30");
        await Assertions.Expect(root.Locator(".omni-chat-time").Last).ToHaveTextAsync("03:30");
    }

    [Theory]
    [InlineData("pt-BR", "exemplos")]
    [InlineData("en-US", "examples")]
    public async Task Showcase_GroupedPage_CountsExamplesInChosenLanguage(string culture, string unit)
    {
        await using var context = await fixture.CreateContextAsync();
        await context.AddInitScriptAsync($"localStorage.setItem('omni-showcase-culture', '{culture}');");
        await context.AddCookiesAsync([new Cookie
        {
            Name = ".AspNetCore.Culture", Value = $"c%3D{culture}%7Cuic%3D{culture}", Url = fixture.BaseUrl
        }]);
        var page = await OpenAsync(context, "slider-rating");
        var count = page.Locator(".sc-aside-count").First;
        await Assertions.Expect(count).ToContainTextAsync(unit);
        Assert.True(int.Parse(await count.Locator("strong").TextContentAsync() ?? "0") > 0);
        await Assertions.Expect(page.Locator(".omni-rating").First).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".omni-slider").First).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("horizontal", "prev")]
    [InlineData("vertical", "next")]
    public async Task Splitter_KeyboardToggle_PreservesFocusAcrossBothActions(string axis, string side)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context, "splitter");
        var toggle = page.Locator($".omni-splitter-{axis} .omni-splitter-collapse-{side}").First;
        await toggle.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        var expanded = page.Locator($".omni-splitter-{axis} .omni-splitter-expand-{side}").First;
        await Assertions.Expect(expanded).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(toggle).ToBeFocusedAsync();
    }

    private async Task<IPage> OpenAsync(IBrowserContext context, string route)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }
}
