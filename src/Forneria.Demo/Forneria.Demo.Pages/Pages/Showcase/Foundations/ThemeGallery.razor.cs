using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class ThemeGallery
{
    private const string Key = "themes.gallery.v1";
    [Inject] private IWorkspacePresetStore Store { get; set; } = default!;
    [Parameter, EditorRequired] public ThemeDefinition Definition { get; set; } = default!;
    [Parameter, EditorRequired] public EventCallback<ThemeDefinition> Apply { get; set; }

    private Dictionary<string, List<ThemeDefinition>> _themes = new(StringComparer.OrdinalIgnoreCase);
    private string _message = "";
    private string _name = "";
    private string? _removing;
    private string? _source;
    private bool _busy = true;
    private bool _valid;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        await ReloadAsync();
        StateHasChanged();
    }

    private async Task ReloadAsync()
    {
        _busy = true;
        _valid = false;
        _removing = null;
        try
        {
            _source = await Store.ReadAsync(Key);
            var loaded = new Dictionary<string, List<ThemeDefinition>>(StringComparer.OrdinalIgnoreCase);
            using var doc = JsonDocument.Parse(_source ?? "{}");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                if (entry.Name.Length is < 1 or > 32 || entry.Name.Trim() != entry.Name ||
                    loaded.Count >= 8 || !loaded.TryAdd(entry.Name, [])) throw new JsonException();
                var versions = loaded[entry.Name];
                foreach (var item in entry.Value.EnumerateArray())
                {
                    if (versions.Count >= 5 || !ThemeDefinition.TryParse(item.GetRawText(), out var theme))
                        throw new JsonException();
                    versions.Add(theme);
                }
                if (versions.Count == 0) throw new JsonException();
            }
            _themes = loaded;
            _valid = true;
            _message = "";
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            _themes.Clear();
            _message = "Galeria inválida. Os dados originais foram preservados.";
        }
        finally
        {
            _busy = false;
        }
    }

    private Task CreateAsync() => CreateAsync(_name.Trim(), Definition);

    private Task CreateAsync(string name, ThemeDefinition definition)
    {
        if (_themes.Count >= 8) _message = "A galeria está cheia.";
        else if (name.Length is < 1 or > 32 || _themes.ContainsKey(name)) _message = "Escolha um nome disponível.";
        else return SaveAsync(name, definition);
        return Task.CompletedTask;
    }

    private Task DuplicateAsync(string name)
    {
        var prefix = name[..Math.Min(name.Length, 22)];
        var index = 1;
        while (_themes.ContainsKey($"{prefix} cópia {index}")) index++;
        return CreateAsync($"{prefix} cópia {index}", _themes[name][0]);
    }

    private async Task SaveAsync(string name, ThemeDefinition? value)
    {
        if (_busy || !_valid) return;
        _busy = true;
        try
        {
            var next = new Dictionary<string, List<ThemeDefinition>>(_themes, _themes.Comparer);
            if (value is null) next.Remove(name);
            else
            {
                var previous = _themes.GetValueOrDefault(name) ?? [];
                if (previous.FirstOrDefault() == value)
                {
                    _message = "Esta versão já está salva.";
                    return;
                }
                next[name] = [value, .. previous.Take(4)];
            }

            var document = new JsonObject();
            foreach (var pair in next)
                document[pair.Key] = new JsonArray(pair.Value.Select(t => JsonNode.Parse(t.ToJson())).ToArray());
            var json = document.ToJsonString();
            if (await Store.ReadAsync(Key) != _source)
            {
                _message = "A galeria mudou em outra janela. Recarregue antes de salvar.";
                return;
            }
            if (!await Store.WriteAsync(Key, json))
            {
                _message = "Armazenamento indisponível.";
                return;
            }
            _source = json;
            _themes = next;
            _removing = null;
            _name = "";
            _message = value is null ? "Tema excluído." : "Versão salva na galeria.";
        }
        finally
        {
            _busy = false;
        }
    }
}
