using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

public partial class OrderDraftExample
{
    [Inject] private IWorkspacePresetStore Store { get; set; } = default!;
    private const string Key = "demo.quote.v1";
    private Orcamento _model = new();
    private DataFormSchema<Orcamento> _schema = default!;
    private bool _delivery = true;
    private bool _priceFirst;
    private bool _dirty;
    private int _version;
    private string _layout = "";
    private string _status = "Exemplo";
    private string _message = "";

    protected override void OnInitialized() => Rebuild();

    private void Rebuild()
    {
        _layout = $$"""{"version":1,"delivery":{{(_delivery ? "true" : "false")}},"priceFirst":{{(_priceFirst ? "true" : "false")}}}""";
        _schema = DataFormSchema<Orcamento>.Create(form =>
        {
            form.AutoGenerateFields(false).Calculate(model => model.Recalcular());
            void Quantity() => form.Field(m => m.Quantidade, f => f.Label("Quantidade")
                .ValidateAsync((value, _, token) =>
                {
                    token.ThrowIfCancellationRequested();
                    return ValueTask.FromResult<string?>(value is >= 1 and <= 10000 ? null : "Informe de 1 a 10000.");
                }));
            void Price() => form.Field(m => m.Preco, f => f.Label("Preço unitário")
                .ValidateAsync((value, _, _) => ValueTask.FromResult<string?>(value is >= 0 and <= 1000000 ? null : "Preço fora do intervalo.")));
            if (_priceFirst) { Price(); Quantity(); }
            else { Quantity(); Price(); }
            if (_delivery)
            {
                form.Field(m => m.Entrega, f => f.Label("Entregar pedido"));
                form.Field(m => m.Endereco, f => f.Label("Endereço").VisibleWhen(m => m.Entrega)
                    .RequiredWhen(m => m.Entrega, "Informe o endereço de entrega."));
            }
        });
        _schema.Recalculate(_model);
    }

    private void MarkDirty()
    {
        _version++;
        _dirty = true;
    }

    private void Import()
    {
        _message = "Esquema inválido.";
        try
        {
            using var doc = JsonDocument.Parse(_layout);
            var root = doc.RootElement;
            if (root.EnumerateObject().Count() != 3 || root.GetProperty("version").GetInt32() != 1) return;
            var delivery = root.GetProperty("delivery").GetBoolean();
            var priceFirst = root.GetProperty("priceFirst").GetBoolean();
            (_delivery, _priceFirst) = (delivery, priceFirst);
            Rebuild();
            _message = "Esquema aplicado.";
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { }
    }

    private async Task SaveAsync()
    {
        var version = ++_version;
        var json = JsonSerializer.Serialize(_model, OrderDraftContext.Default.Orcamento);
        var saved = await Store.WriteAsync(Key, json);
        if (version != _version) return;
        if (!saved) { _message = "Armazenamento indisponível."; return; }
        _dirty = false;
        _message = "";
        _status = "Rascunho salvo";
    }

    private async Task RestoreAsync()
    {
        var version = ++_version;
        var json = await Store.ReadAsync(Key);
        if (version != _version) return;
        _message = "Rascunho ausente ou inválido.";
        if (json == null) return;
        try
        {
            var restored = JsonSerializer.Deserialize(json, OrderDraftContext.Default.Orcamento);
            if (restored is not { Endereco.Length: <= 4096 }) return;
            _model = restored;
            _dirty = false;
            _status = "Rascunho recuperado";
            _message = "";
            Rebuild();
        }
        catch (JsonException) { }
    }
}
