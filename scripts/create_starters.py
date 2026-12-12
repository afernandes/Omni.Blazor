"""Generate installable dotnet new templates and validate every generated host."""
import argparse
import json
from pathlib import Path
import re
import subprocess
from textwrap import dedent

PROFILES = ("blazor-server", "blazor-wasm", "blazor-webapp", "dashboard", "admin", "crud", "saas")


def write(root, name, text):
    path = root / name
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(dedent(text).strip() + "\n", encoding="utf-8")


def create(root, profile, model, fields):
    wasm = profile == "blazor-wasm"
    name = f"omni-{profile}"
    write(root, ".template.config/template.json", json.dumps({
        "author": "Omni.Blazor", "identity": "Omni.Starter." + profile,
        "name": "Omni " + profile, "shortName": name, "sourceName": "OmniStarter",
        "preferNameDirectory": True, "tags": {"language": "C#", "type": "project"},
    }, indent=2))
    sdk = "BlazorWebAssembly" if wasm else "Web"
    extra = "" if not wasm else """
    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly" Version="10.0.16" />
    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly.DevServer" Version="10.0.16" PrivateAssets="all" />"""
    write(root, "OmniStarter.csproj", f"""<Project Sdk="Microsoft.NET.Sdk.{sdk}">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="AndersonN.Omni.Blazor" Version="0.12.0" />{extra}
  </ItemGroup>
</Project>""")
    write(root, "_Imports.razor", """
        @using Microsoft.AspNetCore.Components.Web
        @using static Microsoft.AspNetCore.Components.Web.RenderMode
        @using Omni.Blazor.Components
        @using Omni.Blazor.Models
    """)
    if wasm:
        write(root, "Program.cs", """
            using Microsoft.AspNetCore.Components.Web;
            using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
            using Omni.Blazor;
            using OmniStarter;

            var builder = WebAssemblyHostBuilder.CreateDefault(args);
            builder.RootComponents.Add<App>("#app");
            builder.RootComponents.Add<HeadOutlet>("head::after");
            builder.Services.AddOmniComponents();
            await builder.Build().RunAsync();
        """)
        write(root, "wwwroot/index.html", """
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head>
                <meta charset="utf-8">
                <base href="/">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <link href="OmniStarter.styles.css" rel="stylesheet">
                <title>OmniStarter</title>
            </head>
            <body>
                <div id="app">Carregando…</div>
                <script src="_framework/blazor.webassembly.js"></script>
            </body>
            </html>
        """)
        write(root, "App.razor", "<HeadContent><OmniTheme /></HeadContent>\n<Home />")
    else:
        write(root, "Program.cs", """
            using Omni.Blazor;
            using OmniStarter;

            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddRazorComponents().AddInteractiveServerComponents();
            builder.Services.AddOmniComponents();

            var app = builder.Build();
            app.UseAntiforgery();
            app.MapStaticAssets();
            app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
            app.Run();
        """)
        write(root, "App.razor", """
            @page "/"
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head>
                <meta charset="utf-8" />
                <base href="/" />
                <meta name="viewport" content="width=device-width, initial-scale=1" />
                <title>OmniStarter</title>
                <OmniTheme />
                <link href="OmniStarter.styles.css" rel="stylesheet" />
            </head>
            <body>
                <Home @rendermode="InteractiveServer" />
                <script src="_framework/blazor.web.js"></script>
            </body>
            </html>
        """)
    dashboard = profile != "crud"
    items = "Organizações" if profile == "saas" else model
    heading = "Visão geral" if profile == "dashboard" else items
    stats = f'<OmniStat Label="{items}" Value="@Rows.Count.ToString()" Card="true" />' if dashboard else ""
    write(root, "Home.razor", f"""
        <main>
            <header>
                <h1>{heading}</h1>
                <OmniThemePicker />
            </header>
            {stats}
            <OmniDataGridForm TItem="{model}" TKey="Guid" Items="@Rows" Schema="@Schema"
                              ItemsChanged="@Refresh" PersistViewStateKey="{name}.{model}" />
        </main>
        <OmniDialogHost />
    """)
    properties = "\n".join(f'    public string {key} {{ get; set; }} = "";' for key in fields)
    write(root, model + ".cs", f"""namespace OmniStarter;

public sealed record {model}
{{
    public Guid Id {{ get; init; }} = Guid.NewGuid();
{properties}
}}""")
    form = "\n".join(f'            .Field(row => row.{key}, field => field.Label("{key}").Required("Informe {key}."))' for key in fields)
    columns = "\n".join(f'            .Column(row => row.{key})' for key in fields)
    write(root, "Home.razor.cs", f"""using Omni.Blazor.Models;

namespace OmniStarter;

public partial class Home
{{
    private IList<{model}> Rows {{ get; set; }} = [];

    private void Refresh(IList<{model}> rows) => Rows = rows;

    private static readonly DataFormSchema<{model}> Form =
        DataFormSchema<{model}>.Create(form => form.AutoGenerateFields(false)
{form});

    private static readonly DataGridFormSchema<{model}, Guid> Schema =
        DataGridFormSchema<{model}, Guid>.Create(crud => crud
            .Key(row => row.Id)
            .Form(Form)
            .Grid(grid => grid
{columns}
            .AllowSearch())
            .Create(create => create.Factory(() => new {model}()))
            .Edit(edit => edit.Clone(row => row with {{ }}))
            .Delete(delete => delete.Confirm(row => $"Excluir {{row.{fields[0]}}}?")));
}}""")
    write(root, "Home.razor.css", """
        main {
            max-width: 72rem;
            margin: auto;
            padding: clamp(1rem, 4vw, 3rem);
            display: grid;
            gap: 1.5rem;
            font-family: var(--omni-font-ui);
            color: var(--omni-fg);
        }
        header { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; }
        h1 { font-size: clamp(1.4rem, 4vw, 2.2rem); margin: 0; }
    """)


def validate(model, fields):
    names = [model, *fields]
    if not fields or len(fields) > 32 or len(set(names)) != len(names):
        raise ValueError("Choose 1 to 32 distinct fields and a distinct model.")
    for value in names:
        if not re.fullmatch("[A-Z][A-Za-z0-9]{0,63}", value) or value in {
                "App", "Home", "Id", "Program", "Guid", "OmniStarter", "EqualityContract", "Clone"}:
            raise ValueError(f"Unsupported identifier: {value!r}")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("output", type=Path)
    parser.add_argument("--model", default="Cliente")
    parser.add_argument("--fields", nargs="+", default=["Nome", "Email"])
    parser.add_argument("--verify", action="store_true")
    parser.add_argument("--source", type=Path, help="Read a C# model with writable string properties using Roslyn.")
    args = parser.parse_args()
    if args.source:
        tool = Path(__file__).resolve().parents[1] / "tools/Omni.Blazor.Architecture"
        result = subprocess.run(["dotnet", "run", "--project", str(tool), "-c", "Release",
                                 "--", "--model", str(args.source.resolve(strict=True))],
                                check=True, capture_output=True, text=True, encoding="utf-8")
        model = json.loads(result.stdout.splitlines()[-1])
        args.model, args.fields = model["name"], model["fields"]
    validate(args.model, args.fields)
    args.output.mkdir(parents=True, exist_ok=False)
    for profile in PROFILES:
        target = args.output / profile
        create(target, profile, args.model, args.fields)
        if args.verify:
            subprocess.run(["dotnet", "build", str(target), "-c", "Release"], check=True)


if __name__ == "__main__":
    main()
