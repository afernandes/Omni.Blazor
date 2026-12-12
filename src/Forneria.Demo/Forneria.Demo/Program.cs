using System.Globalization;
using Forneria.Demo.Components;
using Forneria.Demo.Localization;
using Forneria.Demo.Pages.Localization;
using Forneria.Demo.Pages.Pages.PdvFeature;
using Forneria.Demo.Pages.Services;
using Forneria.Demo.Uploads;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Localization;
using Omni.Blazor;
using Omni.Blazor.Localization;

var builder = WebApplication.CreateBuilder(args);

// Host Server puro — render mode fixo InteractiveServer (sem InteractiveAuto).
// Evita o crash do Hot Reload agent do WebAssembly (.NET 10) ao recarregar.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddLocalization();
builder.Services.AddOmniPseudoLocalization();
builder.Services.AddDemoLocalization();
builder.Services.AddOmniComponents();
builder.Services.AddScoped<IDemoCultureManager, ServerDemoCultureManager>();
builder.Services.AddScoped<FakeOrderService>();
builder.Services.AddScoped<PdvOrderService>();

// HttpClient for server-side prerender of interactive components that may
// hit our own API.
builder.Services.AddHttpClient("self", (sp, c) =>
{
    var server = sp.GetRequiredService<IServer>();
    var addr = server.Features.Get<IServerAddressesFeature>()?.Addresses.FirstOrDefault()
               ?? "https://localhost:7290";
    c.BaseAddress = new Uri(addr);
});
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("self"));

bool uploadsEnabled = builder.Environment.IsDevelopment()
    && builder.Configuration.GetValue<bool>("DemoUploads:Enabled");
builder.Services.AddSingleton(new DemoUploadSettings(uploadsEnabled));
if (uploadsEnabled) builder.Services.AddSingleton<DemoUploadStore>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// SSR fallback: when no route matches, ASP.NET returns 404 with empty body.
// Re-execute the pipeline at /not-found so the user sees our NotFound page.
// On the interactive side, <Router NotFoundPage=…> handles it client-side.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.Use(async (context, next) =>
{
    // Keep upload errors as HTTP responses, without re-executing a POST on the UI route.
    if ((context.Request.Path.StartsWithSegments("/api/uploads") || context.Request.Path.StartsWithSegments("/uploads"))
        && context.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodePagesFeature>() is { } statusPages)
    {
        statusPages.Enabled = false;
    }

    await next(context);
});
app.UseHttpsRedirection();
var supportedCultures = DemoCultures.All.Select(option => CultureInfo.GetCultureInfo(option.Name)).ToArray();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("pt-BR"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});

app.UseAntiforgery();

app.MapGet("/culture/set", (HttpContext context, string culture, string? redirectUri) =>
{
    if (!DemoCultures.IsSupported(culture))
        return Results.BadRequest("Cultura não suportada.");

    context.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
        new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps
        });

    bool localDestination = !string.IsNullOrWhiteSpace(redirectUri)
        && redirectUri.StartsWith("/", StringComparison.Ordinal)
        && !redirectUri.StartsWith("//", StringComparison.Ordinal)
        && !redirectUri.Contains('\\')
        && Uri.IsWellFormedUriString(redirectUri, UriKind.Relative);
    string destination = !localDestination
        ? "/showcase/localization"
        : redirectUri!;
    return Results.LocalRedirect(destination);
});

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(Forneria.Demo.Pages._Imports).Assembly);

if (uploadsEnabled)
{
    app.MapPost("/api/uploads", DemoUploadStore.ReceiveAsync)
        .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(DemoUploadStore.MaxRequestBytes));
    app.MapGet("/uploads/{batch:guid}/{index:int}", DemoUploadStore.Download);
}

app.Run();
