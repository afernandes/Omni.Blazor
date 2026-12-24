using GridBrowser;
using Omni.Blazor;
using Radzen;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<SessionStock>();
builder.Services.AddOmniComponents();
builder.Services.AddRadzenComponents();
builder.WebHost.UseStaticWebAssets();
var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
