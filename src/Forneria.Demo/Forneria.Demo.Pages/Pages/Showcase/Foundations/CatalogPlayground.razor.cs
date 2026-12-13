using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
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
        _status = $"{key}Changed · {value}";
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
        ("OmniButton" or "OmniToggleButton" or "OmniKbd" or "OmniChip" or "OmniLabel" or "OmniSwitch" or
         "OmniCheckBox" or "OmniEyebrow" or "OmniStatusBadge" or "OmniMarkdown");
    private IEnumerable<JsonElement> Properties => Item.GetProperty("parameters").EnumerateArray();
    private IEnumerable<JsonElement> Fields => Properties.Where(p =>
        p.GetProperty("kind").GetString() == "parameter" &&
        (TypeName(p) is "string" or "bool" or "int" or "double" or "decimal" || p.TryGetProperty("enumValues", out _)));
    private IEnumerable<JsonElement> RequiredOrAccessible => Properties.Where(p =>
        p.GetProperty("required").GetBoolean() || Name(p).Contains("Aria", StringComparison.OrdinalIgnoreCase))
        .Concat(Properties.Where(p => p.GetProperty("kind").GetString() == "event"));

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
                return $"{Name(p)}=\"{value}\"";
            });
            var start = string.Join(" ", attributes.Prepend("<" + _name));
            return HasContent ? $"{start}>{Safe(_content)}</{_name}>" : start + " />";
        }
    }

    protected override void OnInitialized() => Reset();
    private void Reset()
    {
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
        switch (_name)
        {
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

    private void Clicked() => _status = $"OnClick · {++_clicks}";
    private async Task CopyAsync() => _status = await Clipboard.TryWriteTextAsync(Snippet) ? "Código copiado." : "Selecione o código para copiar.";
}
