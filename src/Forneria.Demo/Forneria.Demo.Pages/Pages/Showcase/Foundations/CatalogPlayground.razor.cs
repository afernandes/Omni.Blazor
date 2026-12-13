using System.Text.Json;
using Microsoft.AspNetCore.Components;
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
    private JsonElement Item => Items[_name];
    private string Route => Item.TryGetProperty("showcaseRoute", out var path) ? path.GetString()?.TrimStart('/') ?? "" : "";
    private bool HasContent => Item.GetProperty("hasChildContent").GetBoolean() && _name != "OmniButton";
    private IEnumerable<JsonElement> Properties => Item.GetProperty("parameters").EnumerateArray();
    private IEnumerable<JsonElement> Fields => Properties.Where(p =>
        p.GetProperty("kind").GetString() == "parameter" && TypeName(p) is "string" or "bool" or "int" or "double" or "decimal" || p.TryGetProperty("enumValues", out _));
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
        _values.Clear();
        _clicks = 0;
        _status = "";
        _content = "Conteúdo";
        foreach (var field in Fields)
        {
            var key = Name(field);
            if (key is "Title" or "Text" or "Label") _values[key] = "Exemplo";
            if (key == "Value" && _name is "OmniStat" or "OmniProgress") _values[key] = "65";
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
