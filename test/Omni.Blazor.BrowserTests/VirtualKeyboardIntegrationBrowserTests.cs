using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class VirtualKeyboardIntegrationBrowserTests(BrowserFixture fixture)
{
    private async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/virtual-keyboard");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        await page.GetByText("Iniciar atendimento", new() { Exact = true }).ClickAsync();
        await page.GetByTestId("vk-grid").WaitForAsync();
        return page;
    }

    [Fact]
    public async Task Edit_CellThenRow_CommitsOnlyActiveEditorsAndDiscardsCancellation()
    {
        await using var context = await fixture.CreateContextAsync();
        var grid = (await OpenAsync(context)).GetByTestId("vk-grid");
        var body = grid.Locator("tbody");
        var actions = body.Locator(".omni-grid-edit-actions button");
        var field = body.Locator("input");
        var result = grid.Locator("[data-vk-stock]");
        await body.Locator("button[aria-label$='Produto']").ClickAsync();
        await Expect(field).ToHaveCountAsync(1);
        await field.FillAsync("descartar");
        await actions.Last.ClickAsync();
        await body.Locator("button[aria-label$='Lote']").ClickAsync();
        await Expect(field).ToHaveCountAsync(1);
        await field.FocusAsync();
        await field.SelectTextAsync();
        await grid.Locator("[data-vk-text=b]:visible").ClickAsync();
        await actions.First.ClickAsync();
        await Expect(result).ToHaveTextAsync("Café | b");
        await grid.GetByText("Editar linha inteira").ClickAsync();
        await actions.First.ClickAsync();
        await Expect(field).ToHaveCountAsync(2);
        await field.First.FocusAsync();
        await field.First.SelectTextAsync();
        await grid.Locator("[data-vk-text=c]:visible").ClickAsync();
        await grid.Locator("[data-vk-action=Next]").ClickAsync();
        await Expect(field.Last).ToBeFocusedAsync();
        await field.Last.SelectTextAsync();
        await grid.Locator("[data-vk-text=d]:visible").ClickAsync();
        await actions.First.ClickAsync();
        await Expect(result).ToHaveTextAsync("c | d");
    }

    [Fact]
    public async Task Submit_RequiredThenUnavailable_OnlyConfirmsCorrectedReference()
    {
        await using var context = await fixture.CreateContextAsync();
        var form = (await OpenAsync(context)).GetByTestId("vk-form");
        var submit = form.GetByText("Validar referência");
        var input = form.Locator("#vk-reference");
        var result = form.Locator("[data-confirmed]");
        await submit.ClickAsync();
        await Expect(form.GetByText("Informe a referência.").First).ToBeVisibleAsync();
        await input.ClickAsync();
        await form.Locator("[data-vk-text=x]:visible").ClickAsync();
        await submit.ClickAsync();
        await Expect(form.GetByText("Referência indisponível.", new() { Exact = true }).First).ToBeVisibleAsync();
        await Expect(result).ToBeEmptyAsync();
        await input.FocusAsync();
        await input.SelectTextAsync();
        await form.Locator("[data-vk-text=a]:visible").ClickAsync();
        await submit.ClickAsync();
        await Expect(result).ToHaveTextAsync("a");
        await Expect(form.GetByText("Referência indisponível.", new() { Exact = true })).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Schedule_SwitchFromTimeToCalendars_CommitsHourAndLeavesCalendarsUnobstructed()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var section = page.GetByTestId("vk-schedule");
        var hour = section.Locator(".omni-numeric-input").First;
        var digit = section.Locator("[data-vk-text='8']:visible").First;
        var output = section.Locator("[data-schedule]");
        await hour.ClickAsync();
        await hour.SelectTextAsync();
        await digit.ClickAsync();
        await section.Locator("#vk-date").ClickAsync();
        await Expect(digit).ToHaveCountAsync(0);
        var days = page.Locator(":popover-open .omni-calendar-day:not(.omni-calendar-day-out):visible");
        await days.Nth(4).ClickAsync();
        await Expect(output).ToHaveTextAsync("5 | – | 08:30");
        await hour.ClickAsync();
        await Expect(digit).ToBeVisibleAsync();
        await section.Locator(".omni-daterange-input").ClickAsync();
        await Expect(digit).ToHaveCountAsync(0);
        await days.Nth(6).ClickAsync();
        await days.Nth(9).ClickAsync();
        await Expect(output).ToHaveTextAsync("5 | 7 – 10 | 08:30");
    }

    [Fact]
    public async Task Rotate_DockedKeyboard_KeepsFieldAndPanelVisibleWithoutLosingInput()
    {
        await using var context = await fixture.CreateContextAsync(hasTouch: true, width: 390, height: 844);
        var page = await OpenAsync(context);
        var field = page.Locator("#vk-reference");
        await field.TapAsync();
        var form = page.GetByTestId("vk-form");
        var key = form.Locator("[data-vk-text=a]:visible");
        await key.TapAsync();
        foreach (var (width, height) in new[] { (844, 390), (390, 844) })
        {
            await page.SetViewportSizeAsync(width, height);
            await page.WaitForFunctionAsync("""
                () => {
                    const input = document.querySelector('#vk-reference').getBoundingClientRect();
                    const panel = document.querySelector('[data-testid=vk-form] [data-open]').getBoundingClientRect();
                    return input.top >= 0 && input.bottom <= panel.top && panel.width > 0 &&
                        panel.left >= 0 && panel.right <= innerWidth && panel.bottom <= innerHeight;
                }
                """, null, new() { Timeout = 5000 });
            await Expect(field).ToBeFocusedAsync();
            await key.TapAsync();
        }
        await Expect(field).ToHaveValueAsync("aaa");
    }

    [Fact]
    public async Task Unmount_ActiveKeyboard_ReleasesPanelsAndStartsWithEmptyReference()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var cycles = int.Parse(Environment.GetEnvironmentVariable("OMNI_VK_CYCLES") ?? "2", CultureInfo.InvariantCulture);
        Assert.InRange(cycles, 2, 1000);
        var session = cycles > 2 ? await context.NewCDPSessionAsync(page) : null;
        var samples = new List<object>();
        var retained = new List<int>();
        var times = new List<double>();
        var start = page.GetByText("Iniciar atendimento", new() { Exact = true });
        var stop = page.GetByText("Encerrar atendimento", new() { Exact = true });
        var input = page.Locator("#vk-reference");
        var form = page.GetByTestId("vk-form");
        for (var i = 1; i <= cycles; i++)
        {
            if (i > 1) await start.ClickAsync();
            await Expect(input).ToHaveValueAsync("");
            var timer = Stopwatch.StartNew();
            await input.FocusAsync();
            await form.Locator("[data-vk-text=a]:visible").ClickAsync();
            await Expect(input).ToHaveValueAsync("a");
            times.Add(timer.Elapsed.TotalMilliseconds);
            if (session is not null)
            {
                await form.EvaluateAsync("""
                    el => {
                        const refs = window.vkProbes ??= [];
                        refs.push([el.querySelector('.omni-vkb-scope'), el.querySelector('input'),
                            el.querySelector('.omni-vkb-panel')].map(node => new WeakRef(node)));
                    }
                    """);
            }
            // Trigger removal without blurring the input or sending outside pointerdown.
            await stop.EvaluateAsync("el => el.click()");
            await Expect(form).ToHaveCountAsync(0);
            await Expect(page.Locator(".omni-vkb-panel[data-open]")).ToHaveCountAsync(0);
            if (session is null || (i != 10 && i != cycles / 2 && i != cycles)) continue;
            await session.SendAsync("HeapProfiler.collectGarbage");
            var survivors = await page.EvaluateAsync<int[]>("""
                () => window.vkProbes.flatMap((group, index) =>
                    group.some(ref => ref.deref() !== undefined) ? [index + 1] : [])
                """);
            // The last render may still own the detached tree until the next paint.
            await page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => done())))");
            await session.SendAsync("HeapProfiler.collectGarbage");
            var afterPaint = await page.EvaluateAsync<int[]>("""
                () => {
                    const expired = window.vkProbes;
                    window.vkProbes = [];
                    return expired.flatMap((group, index) =>
                        group.some(ref => ref.deref() !== undefined) ? [index + 1] : []);
                }
                """);
            retained.AddRange(afterPaint);
            var dom = (await session.SendAsync("Memory.getDOMCounters"))!.Value;
            var heap = (await session.SendAsync("Runtime.getHeapUsage"))!.Value;
            samples.Add(new { cycle = i, survivors, afterPaint, dom, bytes = heap.GetProperty("usedSize").GetInt64() });
        }
        if (session is not null)
        {
            await session.DetachAsync();
            times.Sort();
            var output = new { samples, medianMs = times[cycles / 2], p95Ms = times[(int)Math.Ceiling(cycles * .95) - 1] };
            await File.WriteAllTextAsync(Path.Combine(Path.GetTempPath(), "omni-vk-metrics.json"),
                JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }), TestContext.Current.CancellationToken);
            Assert.Empty(retained);
        }
    }

    [Fact]
    public async Task Render_ActiveServiceSections_PassesAccessibilityChecks()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        foreach (var id in new[] { "vk-grid", "vk-form", "vk-schedule" })
        {
            var report = await page.GetByTestId(id).RunAxe();
            Assert.Empty(report.Violations.Select(rule => rule.Id));
        }
    }
}
