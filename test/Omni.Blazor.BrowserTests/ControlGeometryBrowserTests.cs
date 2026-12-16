using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class ControlGeometryBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Inputs_DensityChanges_MatchTextBoxWithoutShrinkingSpinTargets()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        var reference = new Dictionary<string, int>();
        foreach (var (route, selector) in new[]
        {
            ("textbox", "#text-v1"), ("numeric", ".omni-numeric"),
            ("select", ".omni-select-trigger"), ("select", ".omni-autocomplete-input"),
            ("datepicker", ".omni-datepicker-input")
        })
        {
            await page.GotoAsync($"{fixture.BaseUrl}/showcase/{route}");
            await BrowserFixture.WaitForNavigationFocusAsync(page);
            await page.AddStyleTagAsync(new() { Content = "* { transition: none !important; }" });
            var control = page.Locator($".omni-section-demo {selector}").First;
            await Expect(control).ToBeVisibleAsync();
            foreach (var density in new[] { "compact", "comfortable", "spacious" })
            {
                var height = await control.EvaluateAsync<int>("""
                    (element, density) => {
                        document.documentElement.dataset.density = density;
                        return element.offsetHeight;
                    }
                    """, density);
                if (route == "textbox") reference.Add(density, height);
                Assert.True(Math.Abs(reference[density] - height) <= 1, $"{selector} {density} {height} vs {reference[density]}");
                if (route == "numeric")
                {
                    var spin = control.Locator(".omni-numeric-spinner button");
                    await Expect(spin).ToHaveCountAsync(2);
                    Assert.True(await spin.EvaluateAllAsync<bool>(
                        "buttons => buttons.every(b => b.offsetHeight >= 24 && b.offsetWidth >= 24)"));
                }
            }
        }
        Assert.True(reference["compact"] < reference["comfortable"]);
        Assert.True(reference["comfortable"] < reference["spacious"]);
    }
}
