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

    private IEnumerable<(string Label, string Icon)> Menu => Selected is null
        ? Sections
        : Pages.Select(page => (page.Title, page.Id switch
        {
            "users" => "users",
            "account" => "user",
            "planner" => "calendar",
            "sales" => "shopping-cart",
            _ => "layout-dashboard"
        }));

    private string Current => Selected?.Title ?? _section;

    private void Navigate(string label)
    {
        if (Selected is null) _section = label;
        else _screenId = Prebuilts.Screen.All.First(page => page.Title == label).Id;
    }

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
    private IEnumerable<double> Series => Enumerable.Range(1, 12).Select(i => 20d + (i * _period + Progress) % 74);

    private bool _header = true;
    private bool _bottom;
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
        _bottom = model == "bottom";
        _footer = model == "marketing";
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
        _bottom = _horizontal = _inspector = false;
        Variant = DrawerVariant.Mini;
        _compact = _rtl = _fluid = false;
        _period = 7;
    }

    private async Task ExportAsync()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Markup));
        await Downloads.DownloadAsync("AppLayout.razor", stream, "text/plain");
    }

    [Inject] private ThemePresetStorageService Storage { get; set; } = default!;
    private ThemeDefinition? _custom;
    private string _notice = "";
    private bool _includeAll;
    private bool HasNavigation => _sidebar || _horizontal || _bottom;
    private string LayoutClass => _custom is null ? "omni-atlas" : "omni-atlas atlas-brand-theme";

    private async Task SwitchBrandAsync()
    {
        if (_custom is not null)
        {
            _custom = null;
            _notice = "";
        }
        else if (ThemeDefinition.TryParse(await Storage.LoadAsync(), out var definition) && definition.HasReadablePairs)
        {
            _custom = definition;
            _notice = "Proposta local aplicada ao layout.";
        }
        else
        {
            _notice = "Salve uma proposta com contraste adequado no Theme Studio.";
        }
    }

    private Prebuilts.Screen[] Pages => Selected is not { } home ? [] :
        _includeAll && HasNavigation ? Prebuilts.Screen.All : [home];

    private async Task DownloadAppAsync()
    {
        if (Selected is not { } home) return;
        using var stream = Prebuilts.StarterArchive.Create(home, Pages, Markup, Theme, _custom);
        stream.Position = 0;
        await Downloads.DownloadAsync("Starter.zip", stream, "application/zip");
    }

    private string Links(bool icons)
    {
        if (Selected is null)
            return icons
                ? """<a href="./" aria-label="Painel"><OmniIcon Name="layout-dashboard" /><span>Painel</span></a>"""
                : "<a href='./'>Início</a>";

        return string.Join(Environment.NewLine + "                ", Pages.Select(page =>
        {
            var path = page == Selected ? "./" : page.Id;
            var icon = icons ? $"<OmniIcon Name='{Menu.First(entry => entry.Label == page.Title).Icon}' />" : "";
            return $"<a href='{path}' aria-label='{page.Title}'>{icon}<span>{page.Title}</span></a>";
        }));
    }

    private string DrawerMarkup => !_sidebar ? "" : $$"""
            <OmniDrawer Variant="DrawerVariant.{{Variant}}" Open="{{Flag(_expanded)}}">
                <ChildContent>
                    <a class="atlas-brand" href="./" aria-label="Omni · Início"><b aria-hidden="true"></b><span>Omni</span></a>
                    <nav aria-label="Menu">
                        {{Links(true)}}
                    </nav>
                </ChildContent>
            </OmniDrawer>
        """;

    private string HeaderMarkup => !_header ? "" : $$"""
                <header class="atlas-top" data-fixed="{{Flag(_fixed)}}">
                    {{(_sidebar && Variant != DrawerVariant.Persistent ? "<OmniDrawerToggle Title='Alternar menu' />" : "")}}
                    <strong>Área de trabalho</strong>
                    {{(_horizontal ? "<nav class='atlas-links' aria-label='Navegação superior'>" + Links(false) + "</nav>" : "")}}
                </header>
            """;

    private string Markup => $$"""
        @inherits Microsoft.AspNetCore.Components.LayoutComponentBase
        @using Omni.Blazor.Components
        @using Omni.Blazor.Models

        <OmniLayout Class="{{LayoutClass}}" dir="{{Direction}}" data-profile="{{Profile}}">
        {{DrawerMarkup}}
            <OmniMain NoPadding>
        {{HeaderMarkup}}
                <div class="atlas-content" data-width="{{WidthMode}}">
                    {{(_toolbar ? "<div class='atlas-tools'><a href='./'>Início</a></div>" : "")}}
                    <div class="atlas-workspace">
                        {{(_inspector ? "<aside><OmniCard Elevated><details open><summary>Painel auxiliar</summary><a href='./'>Início</a></details></OmniCard></aside>" : "")}}
                        <div>@Body</div>
                    </div>
                    {{(_bottom ? "<nav class='atlas-links atlas-bottom' aria-label='Navegação inferior'>" + Links(false) + "</nav>" : "")}}
                    {{(_footer ? "<footer class='atlas-footer'>Omni.Blazor</footer>" : "")}}
                </div>
            </OmniMain>
        </OmniLayout>
        """;

    private static readonly Dictionary<string, string> WireframeOptions = new()
    {
        [""] = "Carregar estrutura…",
        ["persistent"] = "Menu persistente",
        ["responsive"] = "Menu responsivo",
        ["inspector"] = "Dois painéis",
        ["bottom"] = "Barras superior e inferior",
        ["marketing"] = "Marketing",
        ["kiosk"] = "Quiosque",
        ["hybrid"] = "Híbrido",
        ["pdv"] = "Estação de venda",
        ["mini"] = "Menu lateral compacto",
        ["toolbar"] = "Barra de ações",
        ["top"] = "Só cabeçalho",
    };

    private static readonly string[] ScreenIdOptions = Prebuilts.Screen.All.Select(screen => screen.Id).Prepend(string.Empty).ToArray();

    private static readonly Dictionary<DrawerVariant, string> VariantOptions = new()
    {
        [DrawerVariant.Mini] = "Compactável",
        [DrawerVariant.Persistent] = "Persistente",
        [DrawerVariant.Responsive] = "Responsivo",
    };

    private static readonly Dictionary<int, string> PeriodOptions = new()
    {
        [7] = "7 dias",
        [30] = "30 dias",
    };
}
