using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class DiagramLabelBrowserTests(BrowserFixture fixture)
{
    private static async Task WaitForCanvasAsync(IPage page)
    {
        // Navigation focus can land before CSS isolation and FitOnMount finish.
        await page.WaitForFunctionAsync("""
            () => {
                const example = document.querySelector('.diagram-example');
                const world = example?.querySelector('.omni-diagram-world');
                if (!world || getComputedStyle(example).display !== 'flex') return false;
                const scale = new DOMMatrix(world.style.transform).a;
                return scale > 0 && scale !== 1 &&
                    [...document.querySelectorAll('.omni-diagram-world')].every(el => el.style.transform);
            }
            """);
    }

    [Theory]
    [InlineData(360)]
    [InlineData(1280)]
    public async Task Minimap_ResponsiveCanvas_KeepsControlsReachableAndCentersTarget(int width)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.SetViewportSizeAsync(width, 800);
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/diagram");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await WaitForCanvasAsync(page);
        var palette = page.GetByRole(AriaRole.Region, new() { Name = "Paleta de atividades" });
        await Expect(palette).ToHaveAttributeAsync("tabindex", "0");
        await palette.FocusAsync();
        await Expect(palette).ToBeFocusedAsync();
        if (width == 360)
        {
            await palette.PressAsync("End");
            await page.WaitForFunctionAsync("() => document.querySelector('.diagram-palette').scrollTop > 0");
        }
        var diagrams = page.Locator(".omni-diagram:has(.omni-diagram-minimap)");
        await Expect(diagrams.First).ToBeVisibleAsync();
        foreach (var canvas in await diagrams.AllAsync())
        {
            await canvas.ScrollIntoViewIfNeededAsync();
            var map = canvas.Locator(".omni-diagram-minimap svg");
            var box = (await canvas.BoundingBoxAsync())!;
            Assert.True(box.Width >= 240, $"Canvas width {box.Width}px at {width}px");
            foreach (var button in await canvas.Locator(".omni-diagram-ctlbtn").AllAsync())
                await button.ClickAsync(new() { Trial = true });
            var error = await map.EvaluateAsync<double>("""
                svg => {
                    const root = svg.closest('.omni-diagram');
                    const bounds = root.getBoundingClientRect();
                    const rect = svg.getBoundingClientRect();
                    const x = Math.round(rect.left + rect.width / 2);
                    const y = Math.round(rect.top + rect.height / 2);
                    const point = new DOMPoint(x, y).matrixTransform(svg.getScreenCTM().inverse());
                    svg.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, clientX: x, clientY: y }));
                    const world = root.querySelector('.omni-diagram-world');
                    const target = new DOMPoint(+svg.dataset.minx + point.x / svg.dataset.scale,
                        +svg.dataset.miny + point.y / svg.dataset.scale).matrixTransform(new DOMMatrix(world.style.transform));
                    return Math.hypot(target.x - bounds.width / 2, target.y - bounds.height / 2);
                }
                """);
            Assert.InRange(error, 0, 1);
        }
    }

    [Fact]
    public async Task Zoom_OppositeSteps_PreserveScaleForButtonsAndWheel()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/diagram");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await WaitForCanvasAsync(page);
        var canvas = page.Locator(".omni-diagram:not(.omni-diagram-readonly)").First;
        var world = canvas.Locator(".omni-diagram-world");
        await canvas.ScrollIntoViewIfNeededAsync();
        await Expect(world).ToHaveAttributeAsync("style", new System.Text.RegularExpressions.Regex("scale"));
        const string readScale = "el => new DOMMatrix(el.style.transform).a";
        var initial = await world.EvaluateAsync<double>(readScale);
        var label = canvas.Locator(".omni-diagram-zoomlabel");
        var initialLabel = await label.InnerTextAsync();
        await canvas.Locator(".omni-diagram-zoomlabel + button").ClickAsync();
        await Expect(label).Not.ToHaveTextAsync(initialLabel);
        await canvas.Locator("button:has(+ .omni-diagram-zoomlabel)").ClickAsync();
        await Expect(label).ToHaveTextAsync(initialLabel);
        Assert.Equal(initial, await world.EvaluateAsync<double>(readScale), 5);
        await canvas.DispatchEventAsync("wheel", new { deltaY = -100 });
        Assert.True(await world.EvaluateAsync<double>(readScale) > initial);
        await canvas.DispatchEventAsync("wheel", new { deltaY = 100 });
        Assert.Equal(initial, await world.EvaluateAsync<double>(readScale), 5);
    }

    [Theory]
    [InlineData("Escape")]
    [InlineData("blur")]
    public async Task Drag_Interrupted_RestoresNodeAndEdges(string interruption)
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/diagram");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await WaitForCanvasAsync(page);
        var canvas = page.Locator(".omni-diagram:not(.omni-diagram-readonly)").First;
        var node = canvas.Locator("[data-dgnode]").First;
        await node.EvaluateAsync("el => el.scrollIntoView({ block: 'center', behavior: 'instant' })");
        await node.HoverAsync();
        var box = (await node.BoundingBoxAsync())!;
        var start = await node.EvaluateAsync<string>("n => n.style.left");
        var edges = canvas.Locator("path.omni-diagram-edge");
        await Expect(edges.First).ToBeAttachedAsync();
        var paths = await edges.EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('d'))");
        await page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(box.X + box.Width / 2 + 50, box.Y + box.Height / 2);
        Assert.NotEqual(start, await node.EvaluateAsync<string>("n => n.style.left"));
        if (interruption == "Escape") await page.Keyboard.PressAsync("Escape");
        else await page.EvaluateAsync("window.dispatchEvent(new Event('blur'))");
        await page.Mouse.UpAsync();
        Assert.Equal(start, await node.EvaluateAsync<string>("n => n.style.left"));
        Assert.Equal(paths, await edges.EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('d'))"));
    }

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
