using Microsoft.Playwright;
using Omni.Blazor.Models;

namespace Omni.Blazor.Interactions;

// One synthetic user per loopback benchmark process. No application data.
internal sealed class RecoveryTrial
{
    public DataGridFormRecovery<RecoveryRow, int>? Slot { get; private set; }

    internal async Task RunAsync(IBrowser browser, string url, CircuitCounters counters)
    {
        foreach (bool enabled in new[] { false, true })
        {
            Slot = enabled ? new(row => row.Copy(), TimeSpan.FromMinutes(1)) : null;
            await using var context = await browser.NewContextAsync();
            var page = await context.NewPageAsync();
            await page.AddInitScriptAsync("""
                window.WebSocket = class extends WebSocket {
                    constructor(...args) {
                        super(...args);
                        if (new URL(this.url).pathname === '/_blazor') window.circuitSocket = this;
                    }
                };
                """);
            await page.GotoAsync(url);
            var edit = page.Locator("tbody button").Filter(new() { HasText = "Editar" });
            var input = page.Locator("input[name=Name]");
            await edit.ClickAsync();
            await Assertions.Expect(input).ToHaveValueAsync("Ana");
            await input.FocusAsync();
            await input.FillAsync("Ana Maria");
            await page.Locator("#ping").DispatchEventAsync("click");
            await page.WaitForFunctionAsync("() => document.querySelector('#renders').textContent === '1'");
            await Assertions.Expect(input).ToHaveValueAsync("Ana Maria");
            int opened = counters.Opened;
            int connected = counters.Connected;
            await page.EvaluateAsync("() => window.circuitSocket.close(4001, 'Reconnect')");
            await page.WaitForFunctionAsync("() => window.circuitSocket.readyState === WebSocket.OPEN");
            await page.Locator("#ping").DispatchEventAsync("click");
            await page.WaitForFunctionAsync("() => document.querySelector('#renders').textContent === '2'");
            if (counters.Opened != opened || counters.Connected != connected + 1)
                throw new InvalidOperationException(
                    $"Recovery={enabled}: circuits {opened}->{counters.Opened}, connections {connected}->{counters.Connected}.");
            await Assertions.Expect(input).ToHaveValueAsync("Ana Maria");

            await context.SetOfflineAsync(true);
            await page.EvaluateAsync("() => window.circuitSocket.close(4001, 'Expire')");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            while (counters.Closed < opened || (enabled && !Slot!.HasDraft))
                await Task.Delay(100, timeout.Token);
            await context.SetOfflineAsync(false);
            await page.ReloadAsync();
            await edit.ClickAsync();
            var value = await input.InputValueAsync();
            Console.WriteLine($"Recovery={enabled} reconnect=preserved expired={value} circuits={counters.Opened}");
            if (counters.Opened != opened + 1 || value != (enabled ? "Ana Maria" : "Ana"))
                throw new InvalidOperationException("Unexpected draft after expiration.");
        }
    }
}
