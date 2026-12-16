using System.IO.Compression;
using System.Text;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

internal static class StarterArchive
{
    public static MemoryStream Create(Screen home, Screen[] pages, string layout, ThemeService theme, ThemeDefinition? custom)
    {
        var output = new MemoryStream();
        using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);

        void Write(string name, string content)
        {
            using var writer = new StreamWriter(archive.CreateEntry(name).Open(), new UTF8Encoding(false));
            writer.WriteLine(content);
        }

        Write("Starter.csproj", """
            <Project Sdk="Microsoft.NET.Sdk.Web">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <Nullable>enable</Nullable>
                <ImplicitUsings>enable</ImplicitUsings>
                <OmniBlazorProject Condition="'$(OmniBlazorProject)' == '' and '$(OmniVersion)' == ''">../src/Omni.Blazor/Omni.Blazor.csproj</OmniBlazorProject>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="$(OmniBlazorProject)" Condition="'$(OmniVersion)' == ''" />
                <PackageReference Include="AndersonN.Omni.Blazor" Version="$(OmniVersion)" Condition="'$(OmniVersion)' != ''" />
              </ItemGroup>
            </Project>
            """);
        Write("README.md", """
            # Aplicativo de demonstração
            Use o SDK .NET 10. Extraia em uma subpasta da raiz do repositório Omni.Blazor e execute `dotnet run`.
            Em outro diretório, defina a variável de ambiente OmniBlazorProject com o caminho absoluto de Omni.Blazor.csproj.
            Quando houver pacote com suporte ao layout Atlas e aos temas utilizados, você pode definir OmniVersion com essa versão.
            Abra o endereço local informado pelo servidor. Use um perfil limpo para testar o tema inicial.
            As páginas usam dados fictícios em memória. O acesso de teste não implementa autenticação nem autorização.
            """);
        Write("Program.cs", """
            using Omni.Blazor;
            using Starter;

            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddRazorComponents().AddInteractiveServerComponents();
            builder.Services.AddOmniComponents();
            var app = builder.Build();
            app.UseStaticFiles();
            app.UseAntiforgery();
            app.MapStaticAssets();
            app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
            app.Run();
            """);
        Write("_Imports.razor", """
            @using Microsoft.AspNetCore.Components
            @using Microsoft.AspNetCore.Components.Routing
            @using Microsoft.AspNetCore.Components.Web
            @using static Microsoft.AspNetCore.Components.Web.RenderMode
            @using Omni.Blazor.Components
            @using Omni.Blazor.Models
            @using Omni.Blazor.Services
            """);
        Write("App.razor", $$"""
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head>
                <meta charset="utf-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1" />
                <base href="/" />
                <title>Área de trabalho</title>
                <OmniTheme Preset="ThemePreset.{{theme.Preset}}" Accent="{{theme.Accent}}"
                           Mode="ThemeMode.{{theme.Mode}}" Density="LayoutDensity.{{theme.Density}}" />
                <link rel="stylesheet" href="Starter.styles.css" />
                {{(custom is null ? "" : "<link rel='stylesheet' href='brand.css' />")}}
            </head>
            <body>
                <Routes @rendermode="new InteractiveServerRenderMode(prerender: false)" />
                <script src="_framework/blazor.web.js"></script>
            </body>
            </html>
            """);
        Write("Routes.razor", """
            <Router AppAssembly="@typeof(App).Assembly">
                <Found Context="routeData">
                    <RouteView RouteData="@routeData" DefaultLayout="@typeof(AppLayout)" />
                    <FocusOnNavigate RouteData="@routeData" Selector="h2" />
                </Found>
            </Router>
            """);
        Write("AppLayout.razor", layout);
        if (custom is not null)
        {
            Write("wwwroot/brand.css", custom.ToCss("atlas-brand-theme"));
            Write("theme.json", custom.ToJson());
        }

        foreach (var component in pages.Select(page => page.Component.Name).Append(nameof(PrebuiltFrame)))
        {
            foreach (var suffix in new[] { ".razor", ".razor.cs", ".razor.css" })
            {
                var file = component + suffix;
                using var stream = typeof(StarterArchive).Assembly.GetManifestResourceStream($"Starter.{file}");
                if (stream is null && suffix == ".razor.css") continue;
                using var reader = new StreamReader(stream ?? throw new InvalidOperationException(file));
                Write(file, reader.ReadToEnd().Replace(typeof(StarterArchive).Namespace!, "Starter", StringComparison.Ordinal));
            }
        }

        foreach (var page in pages)
        {
            var route = page == home ? "/" : "/" + page.Id;
            Write($"Page_{page.Id}.razor", $"@page \"{route}\"\n<{page.Component.Name} />");
        }
        return output;
    }
}
