using System.Collections.Concurrent;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Playwright;
using Omni.Blazor;
using Omni.Blazor.Interactions;

if (args is ["--interrupt-write", var file, var request, "before" or "after"] &&
    Guid.TryParseExact(file, "N", out var storeId) && Guid.TryParseExact(request, "N", out var operationId))
{
    InterruptedWrite.RunChild(storeId, operationId, args[3] == "before");
    return;
}
if (args is ["--durability"])
{
    await DurabilityTrial.RunAsync();
    return;
}
if (args is ["--storage-host", var key] && Guid.TryParseExact(key, "N", out var databaseId))
{
    await StorageHost.RunAsync(databaseId);
    return;
}

bool recovery = args is ["--recovery"];
bool isolation = args is ["--heap-isolation", _];
bool phases = args is ["--heap-phases", _];
string? snapshots = args is ["--heap-snapshots" or "--heap-phases" or "--heap-isolation", var folder] ? Path.GetFullPath(folder) : null;
bool prolonged = snapshots is not null || args is ["--navigation-long"];
bool navigation = prolonged || args is ["--navigation"] or ["--navigation", _];
bool expired = args is ["--http-expired"] or ["--http-expired", _];
bool transport = expired || args is ["--http"] or ["--http", _];
string engine = snapshots is null && (transport || navigation) && args.Length == 2 ? args[1] : "chromium";
if (recovery || transport || navigation) args = [];
int cycles = args.Length == 0 ? 100 : int.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture);
int pause = args.Length < 2 ? 0 : int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture);
ArgumentOutOfRangeException.ThrowIfNegative(pause);
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cycles);
int clients = args.Length < 3 ? 1 : int.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture);
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clients);
bool reconnect = args.Length >= 4 && bool.Parse(args[3]);
int delay = args.Length < 5 ? 0 : int.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture);
ArgumentOutOfRangeException.ThrowIfNegative(delay);
var counters = new CircuitCounters();
var validation = new ValidationProbe(delay);
var builder = WebApplication.CreateBuilder();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.UseStaticWebAssets();
builder.Services.AddSingleton(counters);
builder.Services.AddSingleton<CircuitHandler>(counters);
builder.Services.AddSingleton(validation);
if (recovery || navigation) builder.Services.AddSingleton<RecoveryTrial>();
if (navigation) builder.Services.AddScoped<NavigationProbe>();
if (transport)
{
    builder.Services.AddSingleton<HttpTrial>();
    builder.Services.AddScoped<TrialProvider>();
}
builder.Services.AddRazorComponents().AddInteractiveServerComponents(options =>
{
    if (recovery || expired) options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromSeconds(8);
    if (reconnect) options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromSeconds(15);
});
builder.Services.AddOmniComponents();
await using var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
if (transport) app.Services.GetRequiredService<HttpTrial>().Map(app);
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Urls.Clear();
app.Urls.Add("http://127.0.0.1:0");
await app.StartAsync();
try
{
    using var playwright = await Playwright.CreateAsync();
    var browserType = engine switch
    {
        "chromium" => playwright.Chromium,
        "firefox" => playwright.Firefox,
        "webkit" => playwright.Webkit,
        _ => throw new ArgumentException($"Unknown browser {engine}.")
    };
    await using var browser = await browserType.LaunchAsync();
    if (isolation)
    {
        await NavigationProbe.IsolateAsync(browser, app.Urls.Single(), snapshots!);
        return;
    }
    if (navigation)
    {
        await NavigationProbe.RunAsync(browser, app.Urls.Single(), counters, prolonged, snapshots, phases);
        return;
    }
    if (transport)
    {
        await app.Services.GetRequiredService<HttpTrial>().RunAsync(browser, app.Urls.Single(), counters, expired);
        return;
    }
    if (recovery)
    {
        await app.Services.GetRequiredService<RecoveryTrial>().RunAsync(browser, app.Urls.Single(), counters);
        return;
    }

    var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "measure.js"));
    var errors = new ConcurrentQueue<string>();
    async Task<string> RunClientAsync()
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        page.PageError += (_, error) => errors.Enqueue(error);
        if (reconnect)
        {
            await page.AddInitScriptAsync("""
                window.WebSocket = class extends WebSocket {
                    constructor(...args) {
                        super(...args);
                        if (new URL(this.url).pathname === '/_blazor') window.circuitSocket = this;
                    }
                };
                """);
        }

        await page.GotoAsync(app.Urls.Single());
        await page.Locator("#ready").WaitForAsync();
        if (reconnect)
        {
            await page.Locator("#toggle").ClickAsync();
            await page.Locator("#typing input").FillAsync("bad");
            await page.Locator("#typing [role=alert]").WaitForAsync();
            await page.EvaluateAsync("() => window.circuitSocket.close(4001, 'Reconnect probe')");
            await page.WaitForFunctionAsync("() => window.circuitSocket.readyState === WebSocket.OPEN");
            await page.Locator("#typing input").FillAsync("ok");
            await page.Locator("#typing [role=alert]").WaitForAsync(new() { State = WaitForSelectorState.Detached });
            await page.Locator("#toggle").ClickAsync();
            await page.Locator("#workload").WaitForAsync(new() { State = WaitForSelectorState.Detached });
        }

        return await page.EvaluateAsync<string>(script, new { cycles, pause });
    }

    var results = await Task.WhenAll(Enumerable.Range(0, clients).Select(_ => RunClientAsync()));
    if (!errors.IsEmpty) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
    if (reconnect)
    {
        await counters.VerifyAsync(clients);
        Console.WriteLine($"Circuits opened={counters.Opened} connected={counters.Connected} closed={counters.Closed} disposed={counters.Disposed}");
    }

    validation.Report(clients, reconnect);
    foreach (var result in results) Console.WriteLine(result);
}
finally
{
    await app.StopAsync();
}
