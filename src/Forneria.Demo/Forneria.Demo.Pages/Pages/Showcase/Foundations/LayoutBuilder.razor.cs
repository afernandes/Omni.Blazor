using System.Text;
using Omni.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class LayoutBuilder
{
    [Inject] private FileDownloadService Downloads { get; set; } = default!;

    private static readonly (string Label, string Icon)[] Sections =
        [("Painel", "layout-dashboard"), ("Vendas", "shopping-cart"), ("Clientes", "users")];

    [Inject] private ThemeService Theme { get; set; } = default!;
    [SupplyParameterFromQuery(Name = "wireframe")] private string? InitialWireframe { get; set; }
    [SupplyParameterFromQuery(Name = "prebuilt")] private string? InitialScreen { get; set; }
    private string _screenId = "";
    private Prebuilts.Screen? Selected => Prebuilts.Screen.Find(_screenId);
    private string _wireframe = "";

    protected override void OnInitialized()
    {
        _screenId = Prebuilts.Screen.Find(InitialScreen)?.Id ?? "";
        _wireframe = InitialWireframe ?? "";
        SelectWireframe();
    }

    protected override Task OnAfterRenderAsync(bool firstRender) =>
        firstRender ? Theme.InitializeAsync() : Task.CompletedTask;

    private bool _expanded = true;
    private bool _fixed = true;
    private bool _editing = true;
    private bool _toolbar = true;
    private bool _footer = true;
    private bool _sidebar = true;
    private bool _compact;
    private bool _rtl;
    private bool _fluid;
    private int _period = 7;
    private string _section = "Painel";

    private string Direction => _rtl ? "rtl" : "ltr";
    private string Profile => _compact ? "compact" : "standard";
    private string WidthMode => _fluid ? "fluid" : "fixed";
    private static string Flag(bool value) => value ? "true" : "false";

    private string Metric => _section switch
    {
        "Vendas" => "Pedidos entregues",
        "Clientes" => "Novos clientes",
        _ => "Projetos concluídos"
    };

    private string TotalLabel => _section switch
    {
        "Vendas" => "Pedidos recebidos",
        "Clientes" => "Cadastros iniciados",
        _ => "Projetos ativos"
    };

    private int Total => (_period == 7 ? 25 : 100) * (_section switch { "Vendas" => 7, "Clientes" => 3, _ => 1 });
    private int Progress => (_section switch { "Vendas" => 80, "Clientes" => 60, _ => 72 }) + (_period == 7 ? 0 : 8);
    private int Completed => Total * Progress / 100;
    private IEnumerable<int> Series => Enumerable.Range(1, 12).Select(i => 20 + (i * _period + Progress) % 74);

    private bool _header = true;
    private bool _horizontal;
    private bool _inspector;
    private DrawerVariant Variant { get; set; } = DrawerVariant.Mini;

    private void EnsureHeader()
    {
        if (_sidebar || _horizontal) _header = true;
        if (Variant == DrawerVariant.Persistent) _expanded = true;
    }

    private void SelectWireframe()
    {
        var model = _wireframe;
        Reset();
        if (model is not ("mini" or "toolbar" or "top" or "persistent" or "responsive" or "inspector"
            or "bottom" or "marketing" or "kiosk" or "hybrid" or "pdv")) return;

        _wireframe = model;
        _sidebar = model is "mini" or "persistent" or "responsive" or "inspector" or "hybrid";
        _expanded = _sidebar && model != "mini";
        _toolbar = model is "toolbar" or "pdv";
        _footer = model is "bottom" or "marketing";
        _header = model != "kiosk";
        _fluid = model is "kiosk" or "pdv";
        _horizontal = model is "marketing" or "hybrid";
        _inspector = model is "inspector" or "pdv";
        Variant = model switch
        {
            "persistent" => DrawerVariant.Persistent,
            "responsive" or "hybrid" or "inspector" => DrawerVariant.Responsive,
            _ => DrawerVariant.Mini
        };
    }

    private void Reset()
    {
        _wireframe = "";
        _expanded = _fixed = _toolbar = _footer = true;
        _header = _sidebar = true;
        _horizontal = _inspector = false;
        Variant = DrawerVariant.Mini;
        _compact = _rtl = _fluid = false;
        _period = 7;
    }

    private async Task ExportAsync()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Markup));
        await Downloads.DownloadAsync("AppLayout.razor", stream, "text/plain");
    }

    private string DrawerMarkup => !_sidebar ? "" : $$"""
            <OmniDrawer Variant="DrawerVariant.{{Variant}}" Open="{{Flag(_expanded)}}">
                <ChildContent>
                    <a class="atlas-brand" href="./" aria-label="Omni · Início"><b aria-hidden="true"></b><span>Omni</span></a>
                    <nav aria-label="Menu">
                        <a href="./" aria-label="Painel"><OmniIcon Name="layout-dashboard" /><span>Painel</span></a>
                    </nav>
                </ChildContent>
            </OmniDrawer>
        """;

    private string HeaderMarkup => !_header ? "" : $$"""
            <header class="atlas-top" data-fixed="{{Flag(_fixed)}}">
                    {{(_sidebar && Variant != DrawerVariant.Persistent ? "<OmniDrawerToggle Title='Alternar menu' />" : "")}}
                    <strong>Área de trabalho</strong>
                {{(_horizontal ? "<nav class='atlas-links' aria-label='Navegação superior'><a href='./'>Início</a></nav>" : "")}}
                </header>
            """;

    private string Markup => $$"""
        @inherits Microsoft.AspNetCore.Components.LayoutComponentBase
        @using Omni.Blazor.Components
        @using Omni.Blazor.Models

        <OmniLayout Class="omni-atlas" dir="{{Direction}}" data-profile="{{Profile}}">
        {{DrawerMarkup}}
            <OmniMain NoPadding>
        {{HeaderMarkup}}
            <div class="atlas-content" data-width="{{WidthMode}}">
                    {{(_toolbar ? "<div class='atlas-tools'><a href='./'>Início</a></div>" : "")}}
                    <div class="atlas-workspace">
                    {{(_inspector ? "<aside class='atlas-card'><details open><summary>Painel auxiliar</summary><a href='./'>Início</a></details></aside>" : "")}}
                    <div>@Body</div>
                </div>
                    {{(_footer ? "<footer class='atlas-footer'>Omni.Blazor</footer>" : "")}}
                </div>
            </OmniMain>
        </OmniLayout>
        """;
}
