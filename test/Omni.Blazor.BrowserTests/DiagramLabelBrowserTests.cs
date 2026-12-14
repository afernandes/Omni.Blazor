using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class DiagramLabelBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData("diagram")]
    [InlineData("workflow-designer")]
    public async Task Render_EdgeLabels_PaintsCanvasBehindTextInBothThemes(string route)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var label = page.Locator(".omni-diagram-edgelabel").First;
        await Expect(label).ToBeVisibleAsync();

        await page.AddStyleTagAsync(new() { Content = ".omni-diagram { transition: none !important; }" });
        foreach (var theme in new[] { "light", "dark" })
        {
            await page.EvaluateAsync("theme => document.documentElement.dataset.theme = theme", theme);
            await page.WaitForFunctionAsync("""
                () => {
                    const el = document.querySelector('.omni-diagram-edgelabel');
                    if (!el) return false;
                    const stroke = getComputedStyle(el).stroke;
                    const background = getComputedStyle(el.closest('.omni-diagram')).backgroundColor;
                    return stroke !== 'none' && stroke === background;
                }
                """);
            await Expect(label).ToHaveCSSAsync("stroke-width", "3px");
            Assert.StartsWith("stroke", await label.EvaluateAsync<string>("el => getComputedStyle(el).paintOrder"));
        }
    }
}
