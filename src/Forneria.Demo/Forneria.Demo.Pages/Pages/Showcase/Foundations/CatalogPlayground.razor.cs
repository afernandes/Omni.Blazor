using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground : IDisposable
{
    [Inject] private DialogService Dialogs { get; set; } = default!;
    [Inject] private ClipboardService Clipboard { get; set; } = default!;
    private static readonly IReadOnlyDictionary<string, JsonElement> Items = ReadCatalog();
    private static IReadOnlyDictionary<string, JsonElement> ReadCatalog()
    {
        using var stream = typeof(CatalogPlayground).Assembly.GetManifestResourceStream("Showcase.Components.json")!;
        using var document = JsonDocument.Parse(stream);
        return document.RootElement.GetProperty("components").EnumerateArray().ToDictionary(Name, c => c.Clone());
    }

    private static string Name(JsonElement property) => property.GetProperty("name").GetString()!;
    private static string TypeName(JsonElement property) => property.GetProperty("type").GetString()!.TrimEnd('?');
    private static string Summary(JsonElement p) => p.TryGetProperty("summary", out var text) ? text.GetString() ?? "" : "";
    private static string Safe(string text) => System.Net.WebUtility.HtmlEncode(text).Replace("@", "@@");
    private readonly Dictionary<string, string> _values = [];
    private string _name = "OmniButton";
    private string _theme = "light";
    private string _content = "Conteúdo";
    private string _status = "";
    private int _width = 768;
    private int _clicks;
    private int _revision;
    private bool _showExample;
    private void ToggleExample() => _showExample = !_showExample;
    private static readonly DocumentSource Instructions =
        new("Retirada", DocumentKind.Text, Text: "Apresente o número do pedido no balcão.");

    private static readonly string[] Cities = ["Recife", "Curitiba", "Manaus", "Belém", "Fortaleza"];
    private static readonly ChartSeries[] Orders =
    [
        new()
        {
            Title = "Pedidos",
            Type = ChartSeriesType.Column,
            Points = [new() { Category = "Seg", Value = 12 }, new() { Category = "Ter", Value = 19 },
                      new() { Category = "Qua", Value = 15 }]
        }
    ];

    private OmniForm<PlaygroundContact>? _form;
    private OmniPropertyGrid<PlaygroundContact>? _propertyGrid;
    private PlaygroundContact _contact = new();
    private bool MultipleCities => _name is "OmniCheckBoxList" or "OmniMultiSelect" or "OmniMultiListBox";
    private bool IsCitySelector => MultipleCities || _name is "OmniRadioGroup" or "OmniListBox" or "OmniEntityPicker" or "OmniSelect" or "OmniAutoComplete";
    private string? SelectedCity => Get("Value") is { Length: > 0 } value ? value : null;
    private string[] SelectedCities => Get("Value").Split(',', StringSplitOptions.RemoveEmptyEntries);
    private void CitiesChanged(IEnumerable<string>? cities) => Update("Value", string.Join(",", cities ?? []));
    private void ToggleCity(string city, bool selected) =>
        CitiesChanged(selected ? SelectedCities.Union([city]) : SelectedCities.Except([city]));
    private OmniCommand[] _commands = [];

    private Task RunCommandAsync(string label)
    {
        RecordEvent($"Ação executada · {label}");
        return InvokeAsync(StateHasChanged);
    }

    private void Submitted() => _status = $"OnValidSubmit · {_contact.Nome}";
    private void Invalid() => _status = "OnInvalidSubmit";

    private RecurrenceRule? _rule;
    private void ClosedChat() => RecordEvent("ChatCleared");
    private void SelectOption(bool value) => Update("Selected", value ? "true" : "false");
    private void CompleteEntry() => RecordEvent("OnEnter");
    private bool Disabled => Flag("Disabled");
    private string Caption => Get("Label") is { Length: > 0 } text ? text : "Exemplo";
    private string AccessibleLabel => Get("AriaLabel") is { Length: > 0 } text ? text : "Valor de exemplo";
    private ComponentSize Size => Choice("Size", ComponentSize.Md);
    private int Stars => Number("Max", 5, 1, 10);
    private int Total => Number("TotalCount", 120, 0, 100000);
    private int PageSize => Number("PageSize", 10, 1, 1000);
    private int PageIndex => Number("CurrentPage", 0, 0, Math.Max(0, (Total - 1) / PageSize));

    private int Number(string key, int fallback, int min, int max) =>
        int.TryParse(Get(key), CultureInfo.InvariantCulture, out int n) ? Math.Clamp(n, min, max) : fallback;

    private double Real(double min, double max) =>
        double.TryParse(Get("Value"), NumberStyles.Float, CultureInfo.InvariantCulture, out double n) && double.IsFinite(n)
            ? Math.Clamp(n, min, max) : min;

    private void Update(string key, string value)
    {
        _values[key] = value;
        RecordEvent($"{key}Changed · {value}");
    }

    private void BooleanChanged(bool value) => Update("Value", value ? "true" : "false");
    private void ActiveChanged(bool value) => Update("Active", value ? "true" : "false");
    private void TextChanged(string? value) => Update("Value", value ?? "");
    private void RealChanged(double value) => Update("Value", value.ToString(CultureInfo.InvariantCulture));
    private void QuantityChanged(int value) => Update("Value", value.ToString(CultureInfo.InvariantCulture));
    private void PageChanged(int value) => Update("CurrentPage", value.ToString(CultureInfo.InvariantCulture));
    private void Closed() => _status = "OnClosed";

    private JsonElement Item => Items[_name];
    private string Route => Item.TryGetProperty("showcaseRoute", out var path) ? path.GetString()?.TrimStart('/') ?? "" : "";
    private bool HasContent => Item.GetProperty("hasChildContent").GetBoolean() && _name is not
        ("OmniFabMenu" or "OmniSplitButton" or "OmniSpeechToText" or "OmniMenuBar" or "OmniPanelMenuItem" or "OmniPanelMenuSection" or "OmniCardGroup" or "OmniMosaic" or "OmniSplitAsideLabel" or "OmniMessage" or "OmniMenuBarItem" or "OmniTimelineItem" or "OmniStreamingText" or "OmniThinkingBlock" or "OmniSuggestionChips" or "OmniDocumentViewer" or
         "OmniBottomSheet" or "OmniMenuItem" or
         "OmniSpreadsheet" or "OmniTreeItem" or
         "OmniCheckBoxList" or "OmniRadio" or
         "OmniPanelMenu" or "OmniToolBar" or
         "OmniDescriptionList" or "OmniResult" or "OmniIcon" or
         "OmniStepper" or "OmniCarousel" or "OmniAvatarGroup" or "OmniOverlay" or
         "OmniDiagramCanvas" or "OmniStatGroup" or "OmniTabs" or "OmniAccordion" or "OmniSplitter" or "OmniMenu" or "OmniPopover" or "OmniConfirmPrompt" or "OmniForm" or "OmniFormField" or "OmniValidationSummary" or "OmniGantt" or "OmniBento" or "OmniTimeline" or "OmniRadioGroup" or "OmniTree" or "OmniScheduler" or "OmniDataForm" or "OmniDataGrid" or "OmniButton" or "OmniToggleButton" or "OmniKbd" or "OmniChip" or "OmniLabel" or "OmniSwitch" or
         "OmniCheckBox" or "OmniEyebrow" or "OmniStatusBadge" or "OmniMarkdown");
    private IEnumerable<JsonElement> Properties => Item.GetProperty("parameters").EnumerateArray();
    private IEnumerable<JsonElement> Fields => Properties.Where(Editable);
    private static bool Editable(JsonElement property) =>
        property.GetProperty("kind").GetString() == "parameter" &&
        (TypeName(property) is "string" or "bool" or "int" or "double" or "decimal" ||
            property.TryGetProperty("enumValues", out _));

    private string Get(string key) => _values.GetValueOrDefault(key, "");
    private bool Flag(string key) => Get(key) == "true";
    private T Choice<T>(string key, T fallback) where T : struct, Enum =>
        Enum.TryParse<T>(Get(key), out var selected) ? selected : fallback;
    private int Percent => int.TryParse(Get("Value"), out int number) ? Math.Clamp(number, 0, 100) : 0;
    private string Snippet
    {
        get
        {
            var attributes = Fields.Where(p => Get(Name(p)).Length > 0).Select(p =>
            {
                var value = Safe(Get(Name(p)));
                if (p.TryGetProperty("enumValues", out _)) value = TypeName(p) + "." + value;
                if (_name == "OmniCompareValidator" && Name(p) == "Operator") value = "OmniCompareValidator." + value;
                if (_name == "OmniRegexValidator" && Name(p) == "Options") value = "System.Text.RegularExpressions." + value;
                if (_name == "OmniScrollToTopButton")
                {
                    if (Name(p) == "ScrollBehavior") value = "Omni.Blazor.Services." + value;
                    if (Name(p) == "ShowAfterPx") value = ScrollPixels.ToString(CultureInfo.InvariantCulture);
                    if (Name(p) == "ShowAfterPercent") value = ScrollFraction?.ToString(CultureInfo.InvariantCulture) ?? "";
                }
                return $"{Name(p)}=\"{value}\"";
            });
            var start = string.Join(" ", attributes.Prepend("<" + _name));
            if (_name == "OmniRecurrenceEditor") return start + """ @bind-Value="_rule" />""";
            if (_name == "OmniChat") return start + """ CurrentUserId="local" />""";
            if (_name is "OmniFab" or "OmniFabMenuItem") return start + """ OnClick="Clicked" />""";
            if (_name == "OmniSocialButton") return start + """ OnClick="SocialClicked" />""";
            if (_name == "OmniFabMenu")
                return start + """
                    >
                        <OmniFabMenuItem Text="Pedidos" Icon="package" OnClick="ShowOrders" />
                        <OmniFabMenuItem Text="Atualizar" Icon="refresh-cw" OnClick="RefreshList" />
                    </OmniFabMenu>
                    """;
            if (_name == "OmniSplitButton")
                return start + """
                     OnClick="Clicked">
                        <OmniMenuItem Text="Pedidos" Icon="package" OnClick="ShowOrders" />
                        <OmniMenuItem Text="Atualizar" Icon="refresh-cw" OnClick="RefreshList" />
                    </OmniSplitButton>
                    """;
            if (_name == "OmniHero")
                return $$"""
                    {{start}}>
                        <CtaContent>
                            <OmniButton Text="@(_detailsVisible ? "Ocultar detalhes" : "Ver detalhes")"
                                        aria-expanded="@(_detailsVisible ? "true" : "false")" OnClick="@(_ => ToggleDetails())" />
                        </CtaContent>
                        <ChildContent>
                            @if (_detailsVisible)
                            {
                                <p>{{Safe(_content)}}</p>
                            }
                        </ChildContent>
                    </OmniHero>
                    """;
            if (_name == "OmniMosaic")
            {
                var tiles = _suggestions.Select((city, index) =>
                    $"    <OmniMosaicCard Name=\"{Safe(city)}\" Icon=\"package\"{(_highlight && index == 0 ? " Featured" : "")} />");
                return $"{start}>\n{string.Join("\n", tiles)}\n</OmniMosaic>";
            }
            if (_name == "OmniCardGroup")
            {
                var tag = _highlight ? "strong" : "span";
                var cards = _suggestions.Select(city => $"    <OmniCard><{tag}>{Safe(city)}</{tag}></OmniCard>");
                return $"{start}>\n{string.Join("\n", cards)}\n</OmniCardGroup>";
            }
            if (_name == "OmniMenuBar") return start + """><OmniMenuBarItem Text="Pedidos" /></OmniMenuBar>""";
            if (_name == "OmniPanelMenuSection") return start + """><OmniPanelMenuItem Text="Pedidos" /></OmniPanelMenuSection>""";
            if (_name == "OmniSignaturePad") return start + """ @bind-Value="_signature" />""";
            if (_name == "OmniSpeechToTextButton") return start + """ OnResult="Recognized" />""";
            if (_name == "OmniSpeechToText")
                return start + " " + """
                    OnResult="Recognized" Context="speech">
                        <button type="button" disabled="@speech.IsBusy" @onclick="speech.ToggleAsync">
                            @(speech.IsRecording ? "Parar ditado" : "Iniciar ditado")
                        </button>
                    </OmniSpeechToText>
                    """;
            if (_name == "OmniSecurityCode") return start + """ @bind-Value="_code" />""";
            if (_name == "OmniMentionInput") return start + """ ItemsProvider="SuggestPeopleAsync" />""";
            if (_name == "OmniPickList") return start + """ TItem="string" @bind-Source="_available" @bind-Target="_chosen" />""";
            if (_name == "OmniDataFilter")
                return start + $""" TItem="PlaygroundOrder" Data="{PurchaseExpression}" Schema="@OrderFilter" />""";
            if (_name == "OmniMasonry")
            {
                var tag = _highlight ? "strong" : "span";
                var cards = _suggestions.Select(city =>
                    $"    <OmniCard><{tag}>{Safe(city)}</{tag}><p>{Safe(_content)}</p></OmniCard>");
                return $"{start}>\n{string.Join("\n", cards)}\n</OmniMasonry>";
            }
            if (_name == "OmniTreeGridColumn") return start + """ TItem="string" TextSelector="@(item => item)" />""";
            if (_name == "OmniSplitView")
                return start + $"""
                    >
                        <AsideContent><OmniSplitAsideLabel Text="Navegação" /></AsideContent>
                        <ChildContent>{Safe(_content)}</ChildContent>
                    </OmniSplitView>
                    """;
            if (_name == "OmniDataGridColumn")
                return start + " TItem=\"string\" Property=\"@(city => city)\" />";
            if (_name == "OmniCommandPalette")
                return start + " Commands=\"@_commands\" />";
            if (_name == "OmniForm")
                return start + """
                     TModel="PlaygroundContact" Model="@_contact" @ref="_form">
                        <OmniValidationSummary Title="Confira o formulário" />
                        <OmniFormField For="sample-name" Label="Nome" Required ValidationFor="@(() => _contact.Nome)">
                            <OmniTextBox InputId="sample-name" @bind-Value="_contact.Nome" />
                        </OmniFormField>
                        <OmniButton Text="Validar" OnClick="@(_ => _form!.SubmitAsync())" />
                    </OmniForm>
                    """;
            if (_name == "OmniFormField")
                return start + """
                     ValidationFor="@(() => _contact.Nome)">
                        <OmniTextBox InputId="sample-name" @bind-Value="_contact.Nome" />
                    </OmniFormField>
                    """;
            if (_name == "OmniMenu")
                return start + """
                    >
                        <OmniMenuItem Text="Arquivar" OnClick="@Archive" />
                        <OmniMenuItem Text="Excluir" Disabled />
                    </OmniMenu>
                    """;
            if (_name == "OmniPopover")
                return start + """
                    >
                        <Trigger><OmniButton Text="Ações" /></Trigger>
                        <ChildContent>
                            <OmniMenu>
                                <OmniMenuItem Text="Arquivar" OnClick="@Archive" />
                            </OmniMenu>
                        </ChildContent>
                    </OmniPopover>
                    """;
            if (_name == "OmniConfirmPrompt")
                return start + """
                     OnConfirm="@Archive" />
                    """;
            if (_name == "OmniDescriptionList")
                return start + """
                    >
                        <OmniDescriptionItem Term="Origem">Recife</OmniDescriptionItem>
                        <OmniDescriptionItem Term="Destino">Manaus</OmniDescriptionItem>
                    </OmniDescriptionList>
                    """;
            if (_name == "OmniPanelMenu")
                return start + """
                    >
                        <OmniPanelMenuItem Text="Pedidos" Icon="package" OnClick="@ShowOrders" />
                        <OmniPanelMenuItem Text="Relatórios" Disabled />
                    </OmniPanelMenu>
                    """;
            if (_name == "OmniToolBar")
                return start + """
                    >
                        <OmniButton Text="Atualizar" OnClick="@RefreshList" />
                        <OmniButton Text="Exportar" Disabled />
                    </OmniToolBar>
                    """;
            if (_name == "OmniRadio")
                return start + """
                     TValue="string" Value="Retirada" />
                    """;
            if (_name == "OmniSpreadsheet")
                return start + """
                     Book="@_book" />
                    """;
            if (_name == "OmniTreeItem")
            {
                var template = _highlight
                    ? "<Template Context=\"item\"><strong>@item.Text</strong></Template>"
                    : "";
                var children = _suggestions.Select(city =>
                    $"    <OmniTreeItem Text=\"{Safe(city)}\">{template}</OmniTreeItem>");
                return $"{start}>\n{string.Join("\n", children)}\n</OmniTreeItem>";
            }
            if (_name == "OmniBottomSheet")
                return start + """
                    >
                        <p>Entrega em andamento</p>
                        <OmniButton Text="Fechar detalhes" OnClick="@(_ => OpenChanged(false))" />
                    </OmniBottomSheet>
                    """;
            if (_name == "OmniMenuItem")
                return start + """
                     OnClick="@ConfirmArchive" />
                    """;
            if (_name == "OmniThinkingBlock")
                return start + """
                    >Conferência de disponibilidade</OmniThinkingBlock>
                    """;
            if (_name == "OmniSuggestionChips")
                return start + $""" Suggestions="{SuggestionsExpression}" />""";
            if (_name == "OmniDocumentViewer")
                return start + $""" Source="@(new DocumentSource({JsonSerializer.Serialize(_document.Name)}, DocumentKind.Text, Text: {JsonSerializer.Serialize(_document.Text)}))" />""";
            if (_name == "OmniGlobalSearch") return start + """ Items="@Destinations" QueryChanged="SearchQueryChanged" ResultSelected="DestinationSelected" />""";
            if (_name == "OmniExitPrompt") return start + """ When="@(() => _modified)" />""";
            if (_name == "OmniHotkey") return start + """ OnPressed="ShortcutPressed" />""";
            if (_name == "OmniStepper")
                return start + """
                     OnComplete="@CompleteOrder">
                        <OmniStep Title="Pedido">Confira os produtos</OmniStep>
                        <OmniStep Title="Entrega">Confira o endereço</OmniStep>
                    </OmniStepper>
                    """;
            if (_name == "OmniCarousel")
                return start + """
                    >
                        <OmniCarouselItem>Pedido recebido</OmniCarouselItem>
                        <OmniCarouselItem>Pedido em preparo</OmniCarouselItem>
                        <OmniCarouselItem>Pedido enviado</OmniCarouselItem>
                    </OmniCarousel>
                    """;
            if (_name == "OmniAvatarGroup")
                return start + """
                    >
                        <OmniAvatar Initials="AS" aria-label="Ana Silva" />
                        <OmniAvatar Initials="BC" aria-label="Bruno Costa" />
                    </OmniAvatarGroup>
                    """;
            if (_name == "OmniOverlay")
                return start + """
                    >
                        <OmniButton Text="Fechar camada" OnClick="@(_ => OpenChanged(false))" />
                    </OmniOverlay>
                    """;
            if (_name == "OmniTabs")
                return start + """
                    >
                        <OmniTabItem Title="Resumo">Pedido recebido</OmniTabItem>
                        <OmniTabItem Title="Entrega">Saiu para entrega</OmniTabItem>
                    </OmniTabs>
                    """;
            if (_name == "OmniAccordion")
                return start + """
                    >
                        <OmniAccordionItem Title="Resumo">Pedido recebido</OmniAccordionItem>
                        <OmniAccordionItem Title="Entrega">Saiu para entrega</OmniAccordionItem>
                    </OmniAccordion>
                    """;
            if (_name == "OmniSplitter")
                return start + """
                    >
                        <OmniSplitterPane Size="40%" Min="20%">Resumo</OmniSplitterPane>
                        <OmniSplitterPane Min="20%">Pedido recebido</OmniSplitterPane>
                    </OmniSplitter>
                    """;
            if (_name == "OmniDiagramCanvas")
                return start + """
                     Nodes="@Flow.Nodes" Edges="@Flow.Edges" Style="height:320px" />
                    """;
            if (_name == "OmniStatGroup")
                return start + """
                    >
                        <OmniStat Label="Recebidos" Value="46" />
                        <OmniStat Label="Entregues" Value="39" />
                    </OmniStatGroup>
                    """;
            if (_name == "OmniVirtualize")
                return start + $"""
                     TItem="string" Items="@(Products[..{_products.Length}])" ItemSize="40">
                        <ItemContent Context="product">
                            <div style="height:40px">{(_highlight ? "<strong>@product</strong>" : "@product")}</div>
                        </ItemContent>
                    </OmniVirtualize>
                    """;
            if (_name == "OmniGantt")
                return start + """
                     TItem="string" Data="@Activities" Schema="@Plan" ViewStart="@ProjectStart"
                               ViewEnd="@ProjectStart.AddDays(10)">
                        <OmniGanttColumn TItem="string" Title="Etapa" Property="@(task => task)" Width="160px" />
                    </OmniGantt>
                    """;
            if (_name == "OmniKanban")
                return start + """
                     TCard="string" Items="@Cards" Columns="@BoardColumns" ColumnSelector="Stage" ColumnSetter="MoveCard"
                                CardId="@(card => card)" CardTitle="@(card => card)" SearchSelector="@(card => card)" />
                    """;
            if (_name == "OmniBreadcrumb") return start + """ Items="@Trail" />""";
            if (_name == "OmniBento")
                return start + """
                    >
                        <OmniBentoItem>Pedidos</OmniBentoItem>
                        <OmniBentoItem>Entregas</OmniBentoItem>
                        <OmniBentoItem>Estoque</OmniBentoItem>
                    </OmniBento>
                    """;
            if (_name == "OmniPassword") return start + """ @bind-Value="_password" />""";
            if (_name == "OmniPasswordStrength") return start + """ Password="@_password" />""";
            if (_name == "OmniTagInput") return start + $""" Suggestions="{SuggestionsExpression}" @bind-Value="_tags" />""";
            if (_name == "OmniSegmentedControl") return start + """ TValue="string" Items="@Periods" @bind-Value="_period" />""";
            if (_name == "OmniPivotGrid")
                return start + $"""
                     TItem="PlaygroundOrder" Data="{PurchaseExpression}">
                        <Rows>
                            <OmniPivotRow TItem="PlaygroundOrder" Value="@(o => o.City)" Title="Cidade" />
                        </Rows>
                        <Columns>
                            <OmniPivotColumn TItem="PlaygroundOrder" Value="@(o => o.Channel)" Title="Canal" />
                        </Columns>
                        <Values>
                            <OmniPivotValue TItem="PlaygroundOrder" Value="@(o => o.Units)" Title="Unidades" Aggregate="AggregateFunction.Sum" />
                        </Values>
                    </OmniPivotGrid>
                    """;
            if (_name == "OmniTimeline")
                return start + """
                    >
                        <OmniTimelineItem Label="09h" Text="Recebido" />
                        <OmniTimelineItem Label="10h" Text="Em transporte" />
                        <OmniTimelineItem Label="12h" Text="Entregue" />
                    </OmniTimeline>
                    """;
            if (_name == "OmniCalendar")
                return start + """ Selected="@_selectedDay" OnDateSelected="SelectDay" InitialViewDate="@SampleDate" />""";
            if (_name == "OmniTimePicker") return start + """ Time="@_time" TimeChanged="ChangeTime" />""";
            if (_name == "OmniSparkline") return start + $" Data=\"{TrendExpression}\" />";
            if (_name == "OmniDataGrid")
                return start + """
                     TItem="string" Data="@Cities">
                        <Columns>
                            <OmniDataGridColumn TItem="string" Title="Cidade" Property="@(city => city)" />
                        </Columns>
                    </OmniDataGrid>
                    """;
            if (_name == "OmniRangeValidator") return start + $" Min=\"@({LowerLimit})\" Max=\"@({UpperLimit})\" />";
            if (_name == "OmniValidationMessage") return start + """ TValue="string" For="@(() => _contact.Nome)" />""";
            if (_name == "OmniDataAnnotationValidator") return start + """ Property="@(() => _contact.Nome)" />""";
            if (_name == "OmniCustomValidator") return start + """ TValue="string" Validator="@AcceptCode" />""";
            if (_name == "OmniDataFormWizard") return start + """ TModel="PlaygroundContact" Model="@_contact" Schema="@ContactSteps" />""";
            if (_name is "OmniPropertyGrid" or "OmniDataForm") return start + " TModel=\"PlaygroundContact\" Model=\"@_contact\" />";
            if (_name == "OmniChart") return start + " Series=\"@Orders\" />";
            if (_name == "OmniEntityPicker")
                return start + """
                     TItem="string" TKey="string" Items="@Cities" KeySelector="@(city => city)" TextSelector="@(city => city)" @bind-Value="SelectedCity">
                        <Columns>
                            <OmniDataGridColumn TItem="string" Title="Cidade" Property="@(city => city)" />
                        </Columns>
                    </OmniEntityPicker>
                    """;
            if (_name == "OmniDataGridForm")
                return start + """ TItem="PlaygroundContact" TKey="Guid" Schema="@ContactSchema" Items="@_contacts" />""";
            if (_name == "OmniScheduler")
                return start + """ TItem="PlaygroundMeeting" Schema="@Agenda" Data="@Meetings" @bind-Date="_day"><OmniMonthView /></OmniScheduler>""";
            if (_name == "OmniDatePicker") return start + """ TValue="DateTime?" @bind-Value="_date" />""";
            if (_name == "OmniDateRangePicker") return start + """ @bind-From="_from" @bind-To="_to" />""";
            if (_name == "OmniNumeric") return start + """ TValue="decimal" @bind-Value="Quantity" />""";
            if (_name == "OmniTree") return start + """ @bind-Value="_node"><OmniTreeItem Text="Brasil" Value="@("Brasil")" /></OmniTree>""";
            if (_name == "OmniTreeGrid")
                return start + """
                     TItem="string" Items="@Roots" KeySelector="@(item => item)" Children="Branches">
                        <Columns>
                            <OmniTreeGridColumn TItem="string" Title="Local" TextSelector="@(item => item)" IsHierarchyAnchor />
                        </Columns>
                    </OmniTreeGrid>
                    """;
            if (IsCitySelector)
            {
                var type = _name == "OmniAutoComplete" ? "TItem" : "TValue";
                var selector = _name == "OmniAutoComplete" ? " TextSelector=\"@(city => city)\"" : "";
                var selected = MultipleCities
                    ? $"@(new string[] {{ {string.Join(", ", SelectedCities.Select(city => JsonSerializer.Serialize(city)))} }})"
                    : Safe(SelectedCity ?? "");
                var value = selected.Length > 0 ? $" Value=\"{selected}\"" : "";
                if (_name == "OmniRadioGroup")
                {
                    var radios = Cities.Select(city => $"    <OmniRadio TValue=\"string\" Value=\"{Safe(city)}\" Label=\"{Safe(city)}\" />");
                    return $"{start} TValue=\"string\"{value}>\n{string.Join("\n", radios)}\n</OmniRadioGroup>";
                }
                return $"{start} {type}=\"string\" Items=\"@Cities\"{selector}{value} />";
            }
            return HasContent ? $"{start}>{Safe(_content)}</{_name}>" : start + " />";
        }
    }

    protected override void OnInitialized() => Reset();
    private void Reset()
    {
        CancelCopy();
        _book = null;
        _form = null;
        _contact = new();
        _revision++;
        _showExample = false;
        _values.Clear();
        _clicks = 0;
        _status = "";
        _content = "Conteúdo";
        foreach (var field in Fields)
        {
            var key = Name(field);
            if (key is "Title" or "Text" or "Label") _values[key] = "Exemplo";
            if (TypeName(field) == "bool" && field.TryGetProperty("default", out var initial) && initial.ToString() == "true")
                _values[key] = "true";
            if (key == "Value" && _name is "OmniStat" or "OmniProgress" or "OmniProgressCircular" or "OmniSlider") _values[key] = "65";
        }
        _stages.Clear();
        _password = null;
        _tags = [];
        _period = "Dia";
        ResetCapture();
        ResetCollections();
        ResetButtons();
        ResetNavigation();
        ResetSamples();
        LoadExamples();
        switch (_name)
        {
            case "OmniHero":
                _detailsVisible = false;
                _values["Eyebrow"] = "Novidade";
                _values["Title"] = "Pedidos em um só lugar";
                _values["Subtitle"] = "Acompanhe cada etapa da entrega.";
                _content = "Consulte o andamento do pedido pelo código de acompanhamento.";
                break;
            case "OmniMosaicCard":
                _values["Name"] = "Pedidos";
                _values["Meta"] = "Em preparo";
                _values["Icon"] = "grid";
                break;
            case "OmniCarouselItem":
                _slide = 0;
                _content = "Pedido recebido";
                break;
            case "OmniFileUpload":
                _values["LabelText"] = "Escolher arquivos locais";
                _values["HintText"] = "Os arquivos ficam no navegador.";
                _values["MaxFileCount"] = "3";
                break;
            case "OmniVirtualKeyboard":
                _values["Type"] = "Numeric";
                _values["AriaLabel"] = "Teclado de teste";
                _values["MaxLength"] = "12";
                break;
            case "OmniRecurrenceEditor":
                _rule = new(new(2027, 1, 1), new(9, 0), RecurrenceFrequency.Daily, TimeZoneId: "America/Sao_Paulo");
                _values["PreviewCount"] = "3";
                break;
            case "OmniChat":
                _values["Title"] = "Conversa local";
                _values["Placeholder"] = "Escreva uma mensagem";
                _values["InputLabel"] = "Mensagem";
                _values["SendLabel"] = "Enviar mensagem";
                _values["EmptyMessage"] = "Comece a conversa";
                _values["ShowClearButton"] = "true";
                break;
            case "OmniOptionCard":
                _values["Title"] = "Retirada";
                _values["Description"] = "Disponível hoje";
                _content = "Loja central";
                break;
            case "OmniMenuBar":
                _values["AriaLabel"] = "Operações";
                break;
            case "OmniPanelMenuItem":
                _values["Text"] = "Pedidos";
                _values["Count"] = "4";
                break;
            case "OmniPanelMenuSection":
                _values["Label"] = "Operações";
                break;
            case "OmniSignaturePad":
                _values["AriaLabel"] = "Área de assinatura";
                _values["ShowToolbar"] = "true";
                _values["Height"] = "220";
                _values["StrokeWidth"] = "2";
                _values["Quality"] = "0.92";
                _values["StrokeColor"] = "#111827";
                _values["BackgroundColor"] = "#ffffff";
                _values["UndoText"] = "Desfazer";
                _values["ClearText"] = "Limpar";
                _values["EmptyText"] = "Sem assinatura";
                _values["SignedText"] = "Assinatura preenchida";
                break;
            case "OmniSpeechToTextButton":
                _values["Title"] = _values["Text"] = "Iniciar ditado";
                _values["StopTitle"] = _values["RecordingText"] = "Parar ditado";
                _values["UnsupportedTitle"] = "Ditado indisponível neste navegador";
                _values["Icon"] = "mic";
                _values["StopIcon"] = "stop-circle";
                _values["BusyIcon"] = "loader";
                _values["ErrorIcon"] = "alert-circle";
                _values["BusyText"] = _values["BusyTitle"] = "Aguarde";
                _values["ConnectingText"] = "Conectando";
                _values["StoppingText"] = "Encerrando";
                goto case "OmniSpeechToText";
            case "OmniSpeechToText":
                _values["Language"] = "pt-BR";
                _values["Continuous"] = "false";
                _values["MaxAlternatives"] = "1";
                break;
            case "OmniSecurityCode":
                _values["Count"] = "4";
                _values["Type"] = "Password";
                _values["AriaLabel"] = "Código de teste";
                break;
            case "OmniMentionInput":
                _values["AriaLabel"] = "Mensagem";
                _values["Placeholder"] = "Digite @ para mencionar";
                break;
            case "OmniPickList":
                _values["SourceTitle"] = "Disponíveis";
                _values["TargetTitle"] = "Escolhidas";
                _values["ShowHeader"] = _values["AllowMoveAll"] = _values["AllowFiltering"] = "true";
                _values["Orientation"] = "Vertical";
                _available = Cities;
                _chosen = [];
                break;
            case "OmniDataFilter":
                _values["AddFilterText"] = "Adicionar condição";
                _values["Auto"] = _values["AllowGroups"] = "true";
                break;
            case "OmniTreeGridColumn":
                _values["Title"] = "Local";
                _values["IsHierarchyAnchor"] = "true";
                break;
            case "OmniMessage":
                _values["Author"] = "Assistente";
                _values["AvatarInitials"] = "IA";
                _values["Role"] = "Assistant";
                _values["Text"] = "O pedido está pronto.";
                break;
            case "OmniCitation":
                _values["Index"] = "1";
                _values["Title"] = "Guia de entrega";
                _values["Snippet"] = "Retirada no balcão";
                _values.Remove("Text");
                break;
            case "OmniPromptInput":
                _values["AriaLabel"] = "Pergunta";
                _values["SendLabel"] = "Enviar pergunta";
                _values["Placeholder"] = "Digite uma pergunta de teste";
                break;
            case "OmniCol":
                _values["Size"] = _values["SizeSm"] = "12";
                _values["SizeMd"] = "6";
                _values["SizeLg"] = "4";
                break;
            case "OmniMasonry":
                _values["Columns"] = "2";
                _values["ColumnsSm"] = "1";
                break;
            case "OmniSplitView":
                _values["ShowMobileToggle"] = "true";
                break;
            case "OmniSplitAsideLabel":
                _values["Text"] = "Pedidos";
                break;
            case "OmniPropertyGrid":
                _values["Title"] = "Contato";
                _values["Editable"] = _values["AddDataAnnotationsValidator"] = "true";
                _values["RenderFormElement"] = _values["ShowValidationSummary"] = "true";
                break;
            case "OmniDataFormWizard":
                _values["Linear"] = _values["ShowValidationSummary"] = _values["RenderFormElement"] = "true";
                _values["NextText"] = "Avançar";
                _values["BackText"] = "Voltar";
                _values["CompleteText"] = "Concluir";
                _values["NavigationLabel"] = "Etapas do cadastro";
                break;
            case "OmniValidationMessage":
                _values["ShowAll"] = "true";
                break;
            case "OmniCompareValidator":
            case "OmniRangeValidator":
            case "OmniRegexValidator":
            case "OmniCustomValidator":
            case "OmniDataAnnotationValidator":
            case "OmniRequiredValidator":
            case "OmniEmailValidator":
            case "OmniLengthValidator":
                _reference = "Ana";
                _quantity = 0;
                LowerLimit = 1;
                UpperLimit = 10;
                _values["Pattern"] = PostalPattern;
                _values["OtherComponent"] = "reference";
                _values["MessageSeparator"] = " · ";
                _values["Component"] = "contact";
                _values["ShowMessage"] = "true";
                _values["Text"] = _name switch
                {
                    "OmniCompareValidator" => "Confira os valores.",
                    "OmniRangeValidator" => "Valor fora do intervalo.",
                    "OmniRegexValidator" => "Formato inválido.",
                    "OmniCustomValidator" => "Use o prefixo OM-.",
                    "OmniDataAnnotationValidator" => "",
                    "OmniRequiredValidator" => "Campo obrigatório",
                    "OmniEmailValidator" => "E-mail inválido",
                    _ => "Use de 3 a 12 caracteres"
                };
                if (_name == "OmniLengthValidator")
                {
                    _values["Min"] = "3";
                    _values["Max"] = "12";
                }
                break;
            case "OmniDataGridColumn":
                _values["Title"] = "Cidade";
                _values["Visible"] = "true";
                break;
            case "OmniDescriptionItem":
                _values["Term"] = "Destino";
                break;
            case "OmniTimelineItem":
                _values["Label"] = "10h";
                _values["Text"] = "Em transporte";
                break;
            case "OmniTabItem":
                _values["Title"] = "Resumo";
                break;
            case "OmniAccordionItem":
                _values["Title"] = "Detalhes";
                break;
            case "OmniMenuBarItem":
                _values["Text"] = "Pedidos";
                break;
            case "OmniAppBar":
            case "OmniFooter":
                _values["Fixed"] = "false";
                _content = "Central de pedidos";
                break;
            case "OmniCommandPalette":
                _values["Placeholder"] = "Buscar ação";
                _values["EnableHotkey"] = _values["EnableHistory"] = "false";
                _suggestionText = "Revisar pedido; Consultar entrega";
                ApplySuggestions();
                _status = "";
                break;
            case "OmniForm":
                _values["AddDataAnnotationsValidator"] = "true";
                break;
            case "OmniFormField":
                _values["Label"] = "Nome";
                _values["For"] = "sample-name";
                _values["Required"] = "true";
                break;
            case "OmniValidationSummary":
                _values["Title"] = "Confira o formulário";
                break;
            case "OmniPopover":
                _values["CloseOnContentClick"] = "true";
                break;
            case "OmniConfirmPrompt":
                _values["Title"] = "Arquivar pedido";
                _values["Label"] = "Digite ARQUIVAR";
                _values["ConfirmationText"] = "ARQUIVAR";
                _values["ButtonText"] = "Confirmar";
                _values["CaseSensitive"] = "true";
                break;
            case "OmniDescriptionList":
                _values["Columns"] = "2";
                break;
            case "OmniResult":
                _values["Status"] = "Success";
                _values["Title"] = "Tudo certo";
                _values["Description"] = "Pedido enviado";
                break;
            case "OmniIcon":
                _values["Name"] = "check";
                break;
            case "OmniPanelMenu":
                _values["SectionLabel"] = "Operações";
                break;
            case "OmniRadio":
                _values["Label"] = _values["Value"] = "Retirada";
                break;
            case "OmniCheckBoxList":
                _values["AriaLabel"] = "Cidades";
                break;
            case "OmniSpreadsheet":
                _values["Height"] = "320px";
                _values["FrozenColumns"] = "1";
                break;
            case "OmniTreeItem":
                _values["Text"] = "Centros de distribuição";
                _values["Expanded"] = "true";
                break;
            case "OmniBottomSheet":
                _values["Title"] = "Detalhes";
                _values["CloseOnEsc"] = _values["CloseOnOverlayClick"] = "true";
                _values["ShowCloseButton"] = _values["ShowDragHandle"] = "true";
                break;
            case "OmniMenuItem":
                _values["Text"] = "Arquivar";
                break;
            case "OmniStreamingText":
                _values["Text"] = "Pedido **confirmado**.";
                _values["Markdown"] = _values["Caret"] = "true";
                _values["Placeholder"] = "Aguardando resposta";
                break;
            case "OmniThinkingBlock":
                _values["Title"] = "Etapas";
                break;
            case "OmniSuggestionChips":
                _values["AriaLabel"] = "Cidades";
                break;
            case "OmniDocumentViewer":
                _values["MaxTextCharacters"] = "1000";
                break;
            case "OmniStepper":
                _values["Linear"] = "true";
                _values["ActiveStep"] = "0";
                _values["NextText"] = "Avançar";
                _values["PrevText"] = "Voltar";
                _values["CompleteText"] = "Confirmar";
                break;
            case "OmniCarousel":
                _values["SelectedIndex"] = "0";
                _values["Auto"] = _values["PagerOverlay"] = "false";
                _values["AllowNavigation"] = _values["AllowPaging"] = _values["AllowScroll"] = "true";
                _values["NextAriaLabel"] = "Próxima etapa";
                _values["PrevAriaLabel"] = "Etapa anterior";
                break;
            case "OmniAvatarGroup":
                _values["More"] = "2";
                break;
            case "OmniOverlay":
                _values["Absolute"] = _values["Modal"] = _values["CloseOnEsc"] = "true";
                _values["LockScroll"] = "false";
                break;
            case "OmniTabs":
                _values["ActiveIndex"] = "0";
                break;
            case "OmniSplitter":
                _values["Height"] = "180px";
                break;
            case "OmniDiagramCanvas":
                _values["ReadOnly"] = _values["ShowControls"] = _values["FitOnMount"] = "true";
                break;
            case "OmniStatGroup":
                _values["Columns"] = "2";
                break;
            case "OmniVirtualize":
                _values["Height"] = "240px";
                _values["OverscanCount"] = "3";
                break;
            case "OmniGantt":
                _values["ShowNavigation"] = _values["ShowWeekends"] = "true";
                _values["ZoomLevel"] = "Day";
                _values["RowHeightPx"] = "40";
                break;
            case "OmniKanban":
                _values["ShowCount"] = _values["ShowSearch"] = "true";
                _values["SearchPlaceholder"] = "Pesquisar tarefa";
                break;
            case "OmniBento":
                _values["Columns"] = "3";
                _values["Gap"] = "16";
                break;
            case "OmniPaneHeader":
                _values["Subtitle"] = "Últimos sete dias";
                break;
            case "OmniPivotGrid":
                _values["ShowRowTotals"] = _values["ShowColumnTotals"] = "true";
                _values["GrandTotalText"] = "Total geral";
                _values["TotalsText"] = "Total";
                break;
            case "OmniDiffViewer":
                _values["Before"] = "Pedido recebido";
                _values["After"] = "Pedido enviado";
                _values["AriaLabel"] = "Revisão do pedido";
                break;
            case "OmniDataGrid":
                _values["PageSize"] = "3";
                _values["AriaLabel"] = "Cidades";
                _values["AllowSorting"] = _values["AllowSearch"] = _values["AllowPaging"] = "true";
                break;
            case "OmniDataForm":
                _values["ShowSubmitButton"] = _values["ShowValidationSummary"] = "true";
                _values["SubmitText"] = "Validar";
                break;
            case "OmniChart":
                _values["Title"] = _values["AriaLabel"] = "Pedidos por dia";
                _values["ShowDataTable"] = _values["ShowGrid"] = "true";
                break;
            case "OmniListBox":
            case "OmniMultiListBox":
                _values["AriaLabel"] = "Cidades";
                _values["MaxHeight"] = "240px";
                break;
            case "OmniMultiSelect":
            case "OmniSelect":
            case "OmniAutoComplete":
                _values["Placeholder"] = "Escolha uma cidade";
                if (_name == "OmniSelect") _values["AriaLabel"] = "Cidade";
                break;
            case "OmniAvatar": _values["Initials"] = "AB"; break;
            case "OmniKbd": _values["Text"] = "Ctrl + K"; break;
            case "OmniMarkdown": _values["Text"] = "**Pedido** em andamento"; break;
            case "OmniRating": _values["Value"] = "3"; break;
            case "OmniQtyStepper": _values["Value"] = "2"; break;
            case "OmniPagination": _values["TotalCount"] = "120"; break;
        }
    }

    private void Set(string key, ChangeEventArgs e)
    {
        _values[key] = e.Value is bool state ? state ? "true" : "false" : e.Value?.ToString() ?? "";
        _status = $"{key} · {Get(key)}";
    }

    private async Task ConfirmArchive()
    {
        var revision = _revision;
        var accepted = await Dialogs.Confirm("Arquivar este pedido?", "Confirmar arquivamento",
            new ConfirmOptions { OkButtonText = "Arquivar pedido" });
        if (revision == _revision)
            RecordEvent(accepted == true ? "Pedido arquivado" : "Operação cancelada");
    }

    private void Clicked() => RecordEvent($"OnClick · {++_clicks}");
    private CancellationTokenSource? _pendingCopy;

    private Task CopyAsync() => CopyTextAsync(Snippet, "Código copiado.", "Selecione o código para copiar.");

    private async Task CopyTextAsync(string text, string success, string failure)
    {
        CancelCopy();
        using var current = new CancellationTokenSource();
        _pendingCopy = current;
        try
        {
            var copied = await Clipboard.TryWriteTextAsync(text, current.Token);
            if (!current.IsCancellationRequested)
                _status = copied ? success : failure;
        }
        finally
        {
            if (ReferenceEquals(_pendingCopy, current))
                _pendingCopy = null;
        }
    }

    private void CancelCopy()
    {
        var pending = _pendingCopy;
        _pendingCopy = null;
        pending?.Cancel();
    }

    public void Dispose()
    {
        _revision++;
        CancelCopy();
    }
}
