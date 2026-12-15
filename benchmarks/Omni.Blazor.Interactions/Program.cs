using Microsoft.Playwright;
using Omni.Blazor;
using Omni.Blazor.Interactions;

int cycles = args.Length == 0 ? 100 : int.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture);
int pause = args.Length < 2 ? 0 : int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture);
ArgumentOutOfRangeException.ThrowIfNegative(pause);
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cycles);
var builder = WebApplication.CreateBuilder();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.UseStaticWebAssets();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddOmniComponents();
await using var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Urls.Clear();
app.Urls.Add("http://127.0.0.1:0");
await app.StartAsync();
try
{
    using var playwright = await Playwright.CreateAsync();
    await using var browser = await playwright.Chromium.LaunchAsync();
    var page = await browser.NewPageAsync();
    var errors = new List<string>();
    page.PageError += (_, error) => errors.Add(error);
    await page.GotoAsync(app.Urls.Single());
    await page.Locator("#ready").WaitForAsync();
    var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "measure.js"));
    var result = await page.EvaluateAsync<string>(script, new { cycles, pause });
    if (errors.Count > 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
    Console.WriteLine(result);
}
finally
{
    await app.StopAsync();
}
