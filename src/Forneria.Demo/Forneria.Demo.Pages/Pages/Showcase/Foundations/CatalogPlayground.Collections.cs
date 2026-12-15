using System.Globalization;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private readonly Queue<(long Id, string Message)> _events = new();
    private long _eventNumber;
    private PlaygroundOrder[] _purchases = [];
    private double[] _trend = [];
    private string _points = "";
    private string? _collectionError;
    private bool _detailsVisible;
    private int _slide;

    private void ToggleDetails()
    {
        _detailsVisible = !_detailsVisible;
        RecordEvent(_detailsVisible ? "Detalhes exibidos" : "Detalhes ocultos");
    }

    private void SlideChanged(int index)
    {
        _slide = index;
        RecordEvent($"Etapa {index + 1} de 3");
    }

    private bool _highlight;
    private ChartSeries[] _orders = Orders;
    private ChartSeriesType _seriesType;

    private DocumentSource _document = Instructions;
    private string _documentName = Instructions.Name;
    private string _documentText = Instructions.Text ?? "";

    private void ApplyDocument()
    {
        if (string.IsNullOrWhiteSpace(_documentName) || string.IsNullOrWhiteSpace(_documentText) ||
            _documentName.Length > 80 || _documentText.Length > 5000)
        {
            _collectionError = "Informe o nome e o texto do documento dentro dos limites de 80 e 5.000 caracteres.";
            return;
        }

        _document = new DocumentSource(_documentName.Trim(), DocumentKind.Text, Text: _documentText);
        _collectionError = null;
        RecordEvent($"Documento aplicado · {_document.Name}");
    }

    private bool TrackEvents => IsCitySelector || _name is "OmniFab" or "OmniFabMenu" or "OmniFabMenuItem" or "OmniSocialButton" or "OmniSplitButton"
        or "OmniButton" or "OmniTagInput"
        or "OmniSignaturePad" or "OmniSpeechToText" or "OmniSpeechToTextButton"
        or "OmniFileUpload" or "OmniVirtualKeyboard" or "OmniChat" or "OmniOptionCard"
        or "OmniMenuBar" or "OmniPanelMenuSection" or "OmniPanelMenuItem" or "OmniMenuSeparator"
        or "OmniPickList" or "OmniDataFilter" or "OmniPromptInput" or "OmniMenuBarItem" or "OmniCommandPalette"
        or "OmniSuggestionChips" or "OmniDocumentViewer" or "OmniBottomSheet" or "OmniMenuItem"
        or "OmniToolBar" or "OmniPanelMenu" or "OmniSpreadsheet" or "OmniThinkingBlock"
        or "OmniStep" or "OmniHotkey" or "OmniGlobalSearch" or "OmniExitPrompt"
        or "OmniStepper" or "OmniCarousel" or "OmniCarouselItem" or "OmniHero" or "OmniOverlay"
        or "OmniTabs" or "OmniPopover" or "OmniSegmentedControl" or "OmniKanban" or "OmniGantt";

    private void ResetCollections()
    {
        _events.Clear();
        _document = Instructions;
        _documentName = Instructions.Name;
        _documentText = Instructions.Text ?? "";
        _suggestions = Cities;
        _suggestionText = string.Join("; ", Cities);
        _products = Products;
        _collectionError = null;
        _purchases = InitialPurchases;
        _highlight = false;
        _orders = Orders;
        _seriesType = ChartSeriesType.Column;
        _trend = _name == "OmniChart"
            ? Orders[0].Points.Select(point => point.Value).ToArray()
            : InitialTrend;
        _points = string.Join("; ", _trend.Select(point => point.ToString(CultureInfo.InvariantCulture)));
    }

    private void RecordEvent(string message)
    {
        _status = message;
        if (!TrackEvents) return;
        if (_events.Count == 5) _events.Dequeue();
        _events.Enqueue((++_eventNumber, message));
    }

    private void ApplyPoints()
    {
        var fields = _points.Split(';', StringSplitOptions.TrimEntries);
        var points = new double[fields.Length];
        if (fields.Length is >= 2 and <= 32)
        {
            for (var i = 0; i < fields.Length; i++)
            {
                if (!double.TryParse(fields[i].Replace(',', '.'), NumberStyles.AllowDecimalPoint |
                    NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var point) ||
                    !double.IsFinite(point) || Math.Abs(point) > 1000000)
                {
                    _collectionError = $"Revise o ponto {i + 1}. Use um número entre -1000000 e 1000000.";
                    return;
                }
                points[i] = point;
            }
            _trend = points;
            if (_name == "OmniChart")
            {
                _orders =
                [
                    new()
                    {
                        Title = "Pedidos",
                        Type = _seriesType,
                        Points = points.Select((value, index) => new ChartDataPoint
                        {
                            Category = $"Dia {index + 1}",
                            Value = value
                        }).ToArray()
                    }
                ];
            }
            _collectionError = null;
            _status = $"Data · {points.Length} pontos";
            return;
        }
        _collectionError = "Informe de 2 a 32 pontos separados por ponto e vírgula.";
    }

    private void ChangeUnits(PlaygroundOrder order, ChangeEventArgs args)
    {
        if (!int.TryParse(args.Value?.ToString(), out var units) || units is < 0 or > 9999)
        {
            _collectionError = "Informe uma quantidade inteira de 0 a 9999.";
            _revision++;
            return;
        }
        _purchases = _purchases.Select(row => row == order ? row with { Units = units } : row).ToArray();
        _collectionError = null;
        _status = $"{order.City} · {order.Channel} · {units}";
    }

    private string PurchaseExpression => "@(new PlaygroundOrder[] { " +
        string.Join(", ", _purchases.Select(o => $"new(\"{o.City}\", \"{o.Channel}\", {o.Units})")) + " })";

    private string TrendExpression => "@(new double[] { " +
        string.Join(", ", _trend.Select(point => point.ToString("R", CultureInfo.InvariantCulture))) + " })";
}
