using System.Text;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class LayoutBuilder
{
    [Inject] private FileDownloadService Downloads { get; set; } = default!;

    private static readonly (string Label, string Icon)[] Sections =
        [("Painel", "layout-dashboard"), ("Vendas", "shopping-cart"), ("Clientes", "users")];

    private bool _expanded = true;
    private bool _fixed = true;
    private bool _editing = true;
    private bool _toolbar = true;
    private bool _footer = true;
    private bool _dark;
    private bool _lightMenu;
    private bool _wide;
    private bool _rtl;
    private bool _reference;
    private bool _fluid;
    private int _period = 7;
    private string _section = "Painel";

    private string Direction => _rtl ? "rtl" : "ltr";
    private string Mode => _dark ? "dark" : "light";
    private string Skin => _lightMenu ? "light" : "dark";
    private string Ink => _reference ? "reference" : "accessible";
    private string Profile => _wide ? "wide" : "standard";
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

    private void Reset()
    {
        _expanded = _fixed = _toolbar = _footer = true;
        _dark = _lightMenu = _wide = _rtl = _reference = _fluid = false;
        _period = 7;
    }

    private async Task ExportAsync()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Markup));
        await Downloads.DownloadAsync("AtlasLayout.razor", stream, "text/plain");
    }

    private string Markup => $$"""
        @inherits Microsoft.AspNetCore.Components.LayoutComponentBase
        @using Omni.Blazor.Components
        @using Omni.Blazor.Models

        <OmniLayout Class="omni-atlas" dir="{{Direction}}" data-mode="{{Mode}}" data-skin="{{Skin}}"
                    data-profile="{{Profile}}" data-ink="{{Ink}}">
            <OmniDrawer Variant="DrawerVariant.Mini" Open="{{Flag(_expanded)}}">
                <ChildContent>
                    <a class="atlas-brand" href="./" aria-label="Omni · Início"><b aria-hidden="true"></b><span>Omni</span></a>
                    <nav aria-label="Menu">
                        <a href="./" aria-label="Painel"><OmniIcon Name="layout-dashboard" /><span>Painel</span></a>
                    </nav>
                </ChildContent>
            </OmniDrawer>
            <OmniMain NoPadding>
                <header class="atlas-top" data-fixed="{{Flag(_fixed)}}">
                    <OmniDrawerToggle Title="Alternar menu" />
                    <strong>Área de trabalho</strong>
                </header>
                <div class="atlas-content" data-width="{{WidthMode}}">
                    {{(_toolbar ? "<div class='atlas-tools'><a href='./'>Início</a></div>" : "")}}
                    @Body
                    {{(_footer ? "<footer class='atlas-footer'>Omni.Blazor</footer>" : "")}}
                </div>
            </OmniMain>
        </OmniLayout>
        """;
}
