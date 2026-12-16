using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ThemeMatrixBrowserTests(BrowserFixture fixture)
{
    [Theory]
    [InlineData(360)]
    [InlineData(1280)]
    public async Task Form_AllPresetsAndDensities_KeepContrastAndFitViewport(int width)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/data-form");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.AddStyleTagAsync(new() { Content = "*, *::before, *::after { transition:none!important; animation:none!important }" });
        var form = page.Locator(".omni-data-form").First;
        var input = form.Locator("input[name='Nome']");
        var save = form.GetByRole(AriaRole.Button, new() { Name = "Salvar cliente" });
        await Expect(input).ToBeVisibleAsync();
        await Expect(save).ToBeVisibleAsync();
        var issues = new List<string>();
        foreach (var (preset, accent) in new[]
        {
            ("classic", "amber"), ("oceano", "blue"), ("ambar", "amber"), ("grafite", "indigo"),
            ("farol", "blue"), ("jade", "emerald"), ("metronic", "blue")
        })
        {
            foreach (var theme in new[] { "light", "dark" })
            {
                var previous = 0;
                foreach (var density in new[] { "compact", "comfortable", "spacious" })
                {
                    var scenario = $"{width}/{preset}/{theme}/{density}";
                    await page.EvaluateAsync("values => Object.assign(document.documentElement.dataset, values)",
                        new { preset, accent, theme, density });
                    var height = await input.EvaluateAsync<int>("el => el.offsetHeight");
                    if (height <= previous || height < 24) issues.Add($"{scenario} height {height} after {previous}");
                    previous = height;
                    if (!await form.EvaluateAsync<bool>("""
                        el => {
                            const bounds = el.getBoundingClientRect();
                            return bounds.left >= -1 && bounds.right <= innerWidth + 1 &&
                                el.scrollWidth <= el.clientWidth + 1;
                        }
                        """)) issues.Add($"{scenario} overflow");
                    foreach (var (element, name) in new[] { (input, "Nome"), (save, "Salvar") })
                    {
                        var contrast = await RenderedContrast.MeasureAsync(element);
                        if (contrast < 4.5) issues.Add($"{scenario} {name} {contrast:F3}");
                    }
                }
            }
        }
        Assert.True(issues.Count == 0, string.Join(Environment.NewLine, issues));
    }
}
