using System.Text.Json;
using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private string[] _suggestions = [];
    private string _suggestionText = "";
    private string[] _products = [];

    private string SuggestionsExpression => "@(new string[] { " +
        string.Join(", ", _suggestions.Select(item => JsonSerializer.Serialize(item))) + " })";

    private void ApplySuggestions()
    {
        var values = _suggestionText.Split(';', StringSplitOptions.TrimEntries);
        if (values.Length > 12 || values.Any(value => value.Length is 0 or > 40))
        {
            _collectionError = "Informe de 1 a 12 sugestões de até 40 caracteres, separadas por ponto e vírgula.";
            return;
        }
        _suggestions = values.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        _collectionError = null;
        _status = $"Suggestions · {_suggestions.Length}";
    }

    private void ChangeVolume(ChangeEventArgs args)
    {
        if (args.Value is not string text || !int.TryParse(text, out var count) || count is not (100 or 500 or 1000))
            return;
        _products = Products[..count];
        _status = $"Items · {count}";
    }
}
