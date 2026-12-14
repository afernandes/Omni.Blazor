using System.Globalization;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations;

public partial class CatalogPlayground
{
    private string? _signature;
    private string _transcript = "";
    private bool _unsupported;

    private void ResetCapture()
    {
        _signature = null;
        _transcript = "";
        _unsupported = false;
    }

    private double CaptureNumber(string key, double fallback, double min, double max) =>
        double.TryParse(Get(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            && double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

    private void SignatureChanged(int revision, string? value)
    {
        if (revision != _revision) return;
        _signature = value;
        RecordEvent(string.IsNullOrEmpty(value) ? "Assinatura apagada" : "Assinatura atualizada");
    }

    private void Recognized(int revision, SpeechRecognitionResult result)
    {
        if (revision != _revision) return;
        _transcript = result.Transcript;
        RecordEvent(result.IsFinal ? "OnResult · final" : "OnResult · parcial");
    }

    private void SpeechEvent(int revision, string message)
    {
        if (revision != _revision) return;
        RecordEvent(message);
    }

    private void Unsupported(int revision)
    {
        if (revision != _revision) return;
        _unsupported = true;
        RecordEvent("Reconhecimento de voz indisponível neste navegador.");
    }
}
