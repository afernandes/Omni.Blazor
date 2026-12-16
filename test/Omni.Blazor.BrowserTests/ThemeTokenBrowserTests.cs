using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

public sealed class ThemeTokenBrowserTests
{
    private static async Task VerifyAsync(Func<IPage, Task> verify)
    {
        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Omni.Blazor.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        using var playwright = await Playwright.CreateAsync();
        var engine = Environment.GetEnvironmentVariable("OMNI_BROWSER_ENGINE") ?? "chromium";
        await using var browser = await playwright[engine].LaunchAsync();
        var page = await browser.NewPageAsync();
        await page.SetContentAsync("""
            <!doctype html><html data-accent="blue"><body>
            <main><button class="omni-btn omni-btn-primary omni-btn-md">Save</button>
            <input class="omni-input"><section class="omni-card">Card</section></main>
            <button class="omni-btn omni-btn-primary" id="outside">Outside</button></body></html>
            """);
        await page.AddStyleTagAsync(new() { Path = Path.Combine(root.FullName, "src/Omni.Blazor/wwwroot/css/omni.css") });
        await verify(page);
    }

    [Fact]
    public Task Tokens_NestedOverrides_ResolveComponentThenSemanticWithoutLeaking()
        => VerifyAsync(async page =>
        {
            var main = page.Locator("main");
            var button = main.Locator("button");
            await main.EvaluateAsync("e => e.style.setProperty('--omni-accent', '#123456')");
            await Assertions.Expect(button).ToHaveCSSAsync("background-color", "rgb(18, 52, 86)");
            await main.EvaluateAsync("e => e.style.setProperty('--omni-button-primary', '#112233')");
            await Assertions.Expect(button).ToHaveCSSAsync("background-color", "rgb(17, 34, 51)");
            await Assertions.Expect(page.Locator("#outside")).ToHaveCSSAsync("background-color", "rgb(37, 99, 235)");
        });

    [Fact]
    public Task Tokens_AllAccents_MaintainButtonContrastAndKeyboardFocus()
        => VerifyAsync(async page =>
        {
            var failures = await page.EvaluateAsync<string[]>("""
                () => {
                    const h = document.documentElement, button = document.querySelector('button');
                    button.style.transition = 'none';
                    const lum = color => color.match(/[0-9.]+/g).slice(0,3).reduce((sum,value,i) => {
                        const v = value / 255;
                        return sum + [.2126,.7152,.0722][i] * (v <= .04045 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4);
                    },0);
                    const failures = [];
                    for (const mode of ['light','dark']) {
                        h.dataset.theme = mode;
                        for (const color of 'amber emerald blue violet crimson rose orange teal cyan indigo fuchsia lime'.split(' ')) {
                            h.dataset.accent = color;
                            for (const state of ['--omni-accent','--omni-accent-hover']) {
                                button.style.backgroundColor = 'var(' + state + ')';
                                const style = getComputedStyle(button), a = lum(style.color), b = lum(style.backgroundColor);
                                if ((Math.max(a,b)+.05)/(Math.min(a,b)+.05) < 4.5) failures.push(mode + color + state);
                            }
                        }
                    }
                    return failures;
                }
                """);
            Assert.Empty(failures);
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(page.Locator("main button")).ToHaveCSSAsync("outline-style", "solid");
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(page.Locator("input")).ToHaveCSSAsync("outline-width", "2px");
        });

    [Fact]
    public Task Density_ThreeSizes_ChangesControlsAndKeepsVirtualRowsStable()
        => VerifyAsync(async page =>
        {
            var sizes = await page.EvaluateAsync<string[]>("""
                () => {
                    document.body.insertAdjacentHTML('beforeend',
                        '<div class="omni-grid-scroller"><table class="omni-grid-table"><tbody><tr><td>X</td></tr></tbody></table></div>');
                    const scroller = document.querySelector('.omni-grid-scroller');
                    const top = s => getComputedStyle(document.querySelector(s)).paddingTop;
                    return ['compact','comfortable','spacious'].map(density => {
                        document.documentElement.dataset.density = density;
                        delete scroller.dataset.virtualRows;
                        const cell = top('td');
                        scroller.dataset.virtualRows = 'yes';
                        return [top('input'), top('button'), cell, top('td')].join(',');
                    });
                }
                """);
            Assert.Equal(["6px,5px,7px,12px", "10px,8px,12px,12px", "14px,12px,16px,12px"], sizes);
        });

    [Fact]
    public Task Presets_FormTextAndValidation_MeetContrastOnCanvasAndRaisedSurfaces()
        => VerifyAsync(async page =>
        {
            var failures = await page.EvaluateAsync<string[]>("""
                () => {
                    const root = document.documentElement;
                    const main = document.querySelector('main');
                    main.insertAdjacentHTML('beforeend', '<div class="omni-field-error">Error</div><div class="omni-validation-message">Invalid</div>');
                    const canvas = document.createElement('canvas').getContext('2d');
                    const lum = color => {
                        canvas.fillStyle = color;
                        canvas.fillRect(0, 0, 1, 1);
                        const rgb = canvas.getImageData(0, 0, 1, 1).data.slice(0, 3);
                        return rgb.reduce((sum, value, i) => {
                            const v = value / 255;
                            return sum + [.2126, .7152, .0722][i] * (v <= .04045 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4);
                        }, 0);
                    };
                    const failures = [];
                    for (const family of ['classic', 'oceano', 'ambar']) {
                        root.dataset.preset = family;
                        root.dataset.accent = family === 'oceano' ? 'blue' : 'amber';
                        for (const mode of ['light','dark']) {
                            root.dataset.theme = mode;
                            const tokens = getComputedStyle(root);
                            const value = key => tokens.getPropertyValue('--omni-' + key).trim();
                            const check = (fg, bg) => {
                                const a = lum(fg), b = lum(bg);
                                if ((Math.max(a,b)+.05)/(Math.min(a,b)+.05) < 4.5)
                                    failures.push([family,mode,fg,bg].join(' '));
                            };
                            for (const bg of ['bg', 'bg-elev']) {
                                for (const fg of ['fg', 'fg-muted']) check(value(fg), value(bg));
                                for (const el of main.querySelectorAll('.omni-field-error, .omni-validation-message'))
                                    check(getComputedStyle(el).color, value(bg));
                            }
                            for (const state of ['accent', 'accent-hover']) check(value('accent-fg'), value(state));
                        }
                    }
                    return failures;
                }
                """);
            Assert.Empty(failures);
        });

    [Fact]
    public Task Metronic_SwitchPreset_RestoresCardAndGridStyles()
        => VerifyAsync(async page =>
        {
            await page.Locator("main").EvaluateAsync("""
                e => e.insertAdjacentHTML('beforeend', '<table class="omni-grid-table"><thead><tr><th>Title</th></tr></thead></table>')
                """);
            const string read = "() => ['section','th'].map((s,i) => getComputedStyle(document.querySelector(s))[i ? 'backgroundColor' : 'boxShadow'])";
            var baseline = await page.EvaluateAsync<string[]>(read);
            await page.EvaluateAsync("document.documentElement.dataset.preset='metronic'");
            var active = await page.EvaluateAsync<string[]>(read);
            Assert.NotEqual("none", active[0]);
            Assert.Equal("rgb(244, 244, 245)", active[1]);
            await page.EvaluateAsync("delete document.documentElement.dataset.preset");
            Assert.Equal(baseline, await page.EvaluateAsync<string[]>(read));
        });

    [Fact]
    public Task Motion_CustomPress_RespectsReducedMotion()
        => VerifyAsync(async page =>
        {
            await page.Locator("main").EvaluateAsync("e => e.style.setProperty('--omni-motion-press','420ms')");
            var card = page.Locator("section");
            await card.EvaluateAsync("e => e.classList.add('omni-card-clickable')");
            const string read = "e => getComputedStyle(e).transitionDuration";
            Assert.Contains("0.42s", await card.EvaluateAsync<string>(read));
            await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
            Assert.DoesNotContain("0.42s", await card.EvaluateAsync<string>(read));
        });
}
